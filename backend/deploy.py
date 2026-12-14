"""Despliega AWS Quest en AWS con CloudFormation.

    python backend/deploy.py                       # crea o actualiza la infraestructura
    python backend/deploy.py --web RUTA_WEBGL      # además sube la versión web (S3 + CloudFront)
    python backend/deploy.py --apk RUTA.apk        # además publica el APK para descargarlo desde la web
    python backend/deploy.py --delete              # elimina todo

Crea: ranking (API HTTP + Lambda + DynamoDB), multijugador (API WebSocket + Lambda + DynamoDB)
y alojamiento web (S3 privado + CloudFront). Usa las credenciales y región configuradas
(por ejemplo, AWS CloudShell o `aws configure`). Al terminar escribe las URLs en
AwsQuest/Assets/Resources/aws_config.json para que el juego las use.
"""
import json
import mimetypes
import sys
import time
from pathlib import Path

import boto3
from botocore.exceptions import ClientError

STACK = "aws-quest"
HERE = Path(__file__).resolve().parent
CONFIG_FILE = HERE.parent / "AwsQuest" / "Assets" / "Resources" / "aws_config.json"


def compact(code):
    """Reduce el código para que quepa en línea en CloudFormation (4096 bytes): quita comentarios de
    línea completa, docstrings de una línea y líneas vacías, y usa un espacio por nivel de sangría."""
    out = []
    for line in code.splitlines():
        text = line.strip()
        if not text or text.startswith("#") or (text.startswith('"""') and text.endswith('"""') and len(text) > 5):
            continue
        depth = (len(line) - len(line.lstrip(" "))) // 4
        out.append(" " * depth + text)
    return "\n".join(out) + "\n"


def inline(template, marker, source):
    code = compact((HERE / source).read_text(encoding="utf-8"))
    if len(code.encode("utf-8")) > 4096:
        sys.exit(source + " supera los 4096 bytes permitidos para código en línea.")
    line = next(l for l in template.splitlines() if marker in l and not l.lstrip().startswith("#"))
    indent = line[: len(line) - len(line.lstrip())]
    body = "\n".join((indent + l) if l.strip() else "" for l in code.splitlines())
    return template.replace(line, body)


def build_template():
    template = (HERE / "template.yaml").read_text(encoding="utf-8")
    template = inline(template, "__CODE__", "leaderboard.py")
    template = inline(template, "__MPCODE__", "multiplayer.py")
    return template


def arg(name):
    if name in sys.argv:
        i = sys.argv.index(name)
        if i + 1 < len(sys.argv):
            return sys.argv[i + 1]
    return None


def outputs(cf):
    return {o["OutputKey"]: o["OutputValue"] for o in cf.describe_stacks(StackName=STACK)["Stacks"][0]["Outputs"]}


def deploy_stack(cf):
    template = build_template()
    try:
        cf.describe_stacks(StackName=STACK)
        exists = True
    except ClientError:
        exists = False
    params = dict(StackName=STACK, TemplateBody=template, Capabilities=["CAPABILITY_IAM"])
    try:
        if exists:
            cf.update_stack(**params)
            waiter = "stack_update_complete"
        else:
            cf.create_stack(**params)
            waiter = "stack_create_complete"
        print("Desplegando la infraestructura (CloudFront tarda unos minutos)...")
        cf.get_waiter(waiter).wait(StackName=STACK, WaiterConfig={"Delay": 15, "MaxAttempts": 120})
    except ClientError as e:
        if "No updates are to be performed" not in str(e):
            raise
        print("La infraestructura ya está al día.")


CONTENT_TYPES = {
    ".html": "text/html; charset=utf-8", ".js": "application/javascript", ".wasm": "application/wasm",
    ".data": "application/octet-stream", ".json": "application/json", ".css": "text/css",
    ".png": "image/png", ".ico": "image/x-icon", ".apk": "application/vnd.android.package-archive",
}


def upload_file(s3, bucket, path, key):
    name = path.name
    extra = {}
    inner = name
    if name.endswith(".br"):
        extra["ContentEncoding"] = "br"
        inner = name[:-3]
    elif name.endswith(".gz"):
        extra["ContentEncoding"] = "gzip"
        inner = name[:-3]
    suffix = Path(inner).suffix
    extra["ContentType"] = CONTENT_TYPES.get(suffix) or mimetypes.guess_type(inner)[0] or "application/octet-stream"
    if name == "index.html":
        extra["CacheControl"] = "no-cache"
    elif key.startswith("Build/"):
        extra["CacheControl"] = "public, max-age=31536000, immutable"
    else:
        extra["CacheControl"] = "public, max-age=3600"
    s3.upload_file(str(path), bucket, key, ExtraArgs=extra)


def upload_web(s3, cloudfront, out, folder):
    root = Path(folder)
    if not (root / "index.html").exists():
        sys.exit("No encuentro index.html en " + folder)
    files = [p for p in root.rglob("*") if p.is_file()]
    for p in files:
        key = p.relative_to(root).as_posix()
        upload_file(s3, out["WebBucketName"], p, key)
        print("  subido", key)
    invalidate(cloudfront, out, ["/index.html", "/TemplateData/*"])


def invalidate(cloudfront, out, paths):
    cloudfront.create_invalidation(
        DistributionId=out["WebDistributionId"],
        InvalidationBatch={"Paths": {"Quantity": len(paths), "Items": paths}, "CallerReference": str(time.time())},
    )


def main():
    cf = boto3.client("cloudformation")
    if "--delete" in sys.argv:
        try:
            out = outputs(cf)
            bucket = boto3.resource("s3").Bucket(out["WebBucketName"])
            bucket.objects.all().delete()
        except (ClientError, KeyError):
            pass
        cf.delete_stack(StackName=STACK)
        cf.get_waiter("stack_delete_complete").wait(StackName=STACK, WaiterConfig={"Delay": 15, "MaxAttempts": 120})
        print("Todo eliminado.")
        return
    if "--print" in sys.argv:
        print(build_template())
        return

    deploy_stack(cf)
    out = outputs(cf)
    config = {"api": out["ApiUrl"], "ws": out["WsUrl"]}
    CONFIG_FILE.parent.mkdir(parents=True, exist_ok=True)
    CONFIG_FILE.write_text(json.dumps(config, indent=2), encoding="utf-8")

    s3 = boto3.client("s3")
    cloudfront = boto3.client("cloudfront")
    web = arg("--web")
    if web:
        print("Subiendo la versión web...")
        upload_web(s3, cloudfront, out, web)
    apk = arg("--apk")
    if apk:
        print("Subiendo el APK...")
        upload_file(s3, out["WebBucketName"], Path(apk), "descargas/AwsQuest.apk")
        invalidate(cloudfront, out, ["/descargas/*"])

    print()
    print("CONFIG_JSON=" + json.dumps(config))
    print("Ranking:      ", out["ApiUrl"])
    print("Multijugador: ", out["WsUrl"])
    print("Juego web:    ", out["WebUrl"])
    if apk:
        print("APK Android:  ", out["WebUrl"] + "/descargas/AwsQuest.apk")


if __name__ == "__main__":
    main()
