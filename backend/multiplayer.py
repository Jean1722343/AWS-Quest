import json
import os
import time

import boto3

table = boto3.resource("dynamodb").Table(os.environ["TABLE"])
FIELDS = {"x": float, "z": float, "r": float, "a": int, "e": int, "l": int, "c": int}


def handler(event, context):
    rc = event["requestContext"]
    cid = rc["connectionId"]
    route = rc["routeKey"]
    api = boto3.client("apigatewaymanagementapi", endpoint_url="https://%s/%s" % (rc["domainName"], rc["stage"]))

    if route == "$connect":
        table.put_item(Item={"cid": cid, "ttl": int(time.time()) + 7200})
        return {"statusCode": 200}
    if route == "$disconnect":
        table.delete_item(Key={"cid": cid})
        broadcast(api, cid, {"t": "leave", "id": cid})
        return {"statusCode": 200}

    try:
        body = json.loads(event.get("body") or "{}")
    except ValueError:
        return {"statusCode": 400}
    if not isinstance(body, dict):
        return {"statusCode": 400}

    action = body.get("action")
    if action == "move":
        msg = {"t": "move", "id": cid, "n": str(body.get("n", ""))[:16]}
        for key, cast in FIELDS.items():
            try:
                value = cast(body.get(key, 0))
            except (TypeError, ValueError):
                value = 0
            msg[key] = max(-1000, min(1000, value))
        broadcast(api, cid, msg)
    elif action == "event":
        broadcast(api, cid, {"t": "event", "msg": str(body.get("msg", ""))[:120]})
    return {"statusCode": 200}


def broadcast(api, sender, msg):
    data = json.dumps(msg).encode("utf-8")
    items = table.scan(ProjectionExpression="cid").get("Items", [])
    for item in items:
        if item["cid"] == sender:
            continue
        try:
            api.post_to_connection(ConnectionId=item["cid"], Data=data)
        except api.exceptions.GoneException:
            table.delete_item(Key={"cid": item["cid"]})
        except Exception:
            pass
