"""Despliega (o elimina) el ranking de AWS Quest con CloudFormation.

    python backend/deploy.py            # crea o actualiza
    python backend/deploy.py --delete   # elimina todo

Usa las credenciales y la región configuradas para AWS (por ejemplo con `aws configure`).
Al terminar escribe la URL del API en el proyecto de Unity.
"""
import sys
from pathlib import Path

import boto3
from botocore.exceptions import ClientError

STACK = "aws-quest-ranking"
HERE = Path(__file__).resolve().parent
URL_FILE = HERE.parent / "AwsQuest" / "Assets" / "Resources" / "aws_api_url.txt"


def build_template():
    template = (HERE / "template.yaml").read_text(encoding="utf-8")
    code = (HERE / "leaderboard.py").read_text(encoding="utf-8")
    if len(code.encode("utf-8")) > 4096:
        sys.exit("leaderboard.py supera los 4096 bytes permitidos para código en línea.")
    marker = next(line for line in template.splitlines() if "__CODE__" in line and not line.lstrip().startswith("#"))
    indent = marker[: len(marker) - len(marker.lstrip())]
    indented = "\n".join((indent + line) if line.strip() else "" for line in code.splitlines())
    return template.replace(marker, indented)


def main():
    cf = boto3.client("cloudformation")

    if "--delete" in sys.argv:
        cf.delete_stack(StackName=STACK)
        cf.get_waiter("stack_delete_complete").wait(StackName=STACK)
        URL_FILE.write_text("", encoding="utf-8")
        print("Ranking eliminado.")
        return

    template = build_template()
    if "--print" in sys.argv:
        print(template)
        return

    try:
        cf.describe_stacks(StackName=STACK)
        exists = True
    except ClientError:
        exists = False

    args = dict(StackName=STACK, TemplateBody=template, Capabilities=["CAPABILITY_IAM"])
    try:
        if exists:
            cf.update_stack(**args)
            waiter = "stack_update_complete"
        else:
            cf.create_stack(**args)
            waiter = "stack_create_complete"
        print("Desplegando, tarda uno o dos minutos...")
        cf.get_waiter(waiter).wait(StackName=STACK)
    except ClientError as e:
        if "No updates are to be performed" not in str(e):
            raise
        print("Sin cambios que desplegar.")

    outputs = cf.describe_stacks(StackName=STACK)["Stacks"][0]["Outputs"]
    url = next(o["OutputValue"] for o in outputs if o["OutputKey"] == "ApiUrl")
    URL_FILE.parent.mkdir(parents=True, exist_ok=True)
    URL_FILE.write_text(url, encoding="utf-8")
    print("Ranking desplegado en:", url)
    print("URL guardada en:", URL_FILE)


if __name__ == "__main__":
    main()
