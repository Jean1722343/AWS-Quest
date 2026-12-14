import base64
import json
import os
import re

import boto3
from boto3.dynamodb.conditions import Key
from botocore.exceptions import ClientError

table = boto3.resource("dynamodb").Table(os.environ["TABLE"])
BOARD = "global"
MAX_SCORE = 2000  # máximo alcanzable en una partida: unos 1630 puntos


def resp(code, body):
    return {
        "statusCode": code,
        "headers": {"Content-Type": "application/json; charset=utf-8"},
        "body": json.dumps(body, ensure_ascii=False),
    }


def top():
    r = table.query(
        IndexName="byScore",
        KeyConditionExpression=Key("board").eq(BOARD),
        ScanIndexForward=False,
        Limit=10,
    )
    return [
        {"name": i["name"], "score": int(i["score"]), "level": int(i["level"]), "badges": int(i["badges"])}
        for i in r["Items"]
    ]


def submit(event):
    try:
        raw = event.get("body") or "{}"
        if event.get("isBase64Encoded"):
            raw = base64.b64decode(raw).decode("utf-8")
        d = json.loads(raw)
        pid = str(d["playerId"])
        name = re.sub(r"[^\w \-]", "", str(d["name"])).strip()[:16]
        score, level, badges = int(d["score"]), int(d["level"]), int(d["badges"])
    except (KeyError, ValueError, TypeError, AttributeError):
        return resp(400, {"error": "datos no validos"})
    ok = (
        re.fullmatch(r"[0-9a-f]{32}", pid)
        and name
        and 0 <= score <= MAX_SCORE
        and 1 <= level <= 99
        and 0 <= badges <= 6
    )
    if not ok:
        return resp(400, {"error": "datos no validos"})
    try:
        # Solo se guarda si es la primera vez o si mejora la marca anterior.
        table.put_item(
            Item={"playerId": pid, "board": BOARD, "name": name, "score": score, "level": level, "badges": badges},
            ConditionExpression="attribute_not_exists(playerId) OR score <= :s",
            ExpressionAttributeValues={":s": score},
        )
    except ClientError as e:
        if e.response["Error"]["Code"] != "ConditionalCheckFailedException":
            raise
    return resp(200, {"scores": top()})


def handler(event, context):
    method = event.get("requestContext", {}).get("http", {}).get("method", "GET")
    if method == "POST":
        return submit(event)
    return resp(200, {"scores": top()})
