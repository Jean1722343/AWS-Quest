import json
import os
import time

import boto3

table = boto3.resource("dynamodb").Table(os.environ["TABLE"])
FIELDS = {"x": float, "z": float, "r": float, "a": int, "e": int, "l": int, "c": int}
WORLD = "__world__"   # contador del incidente global (misión en equipo)
GOAL = 150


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
    elif action == "kill":
        # Suma atómica: cada GOAL derrotas de toda la comunidad se resuelve un incidente.
        r = table.update_item(Key={"cid": WORLD}, UpdateExpression="ADD kills :one",
                              ExpressionAttributeValues={":one": 1}, ReturnValues="UPDATED_NEW")
        kills = int(r["Attributes"]["kills"])
        if kills % GOAL == 0:
            broadcast(api, None, {"t": "worldwin", "goal": GOAL, "total": kills})
        elif kills % 5 == 0:
            broadcast(api, None, {"t": "world", "k": kills % GOAL, "goal": GOAL})
    elif action == "world":
        item = table.get_item(Key={"cid": WORLD}).get("Item", {})
        send(api, cid, {"t": "world", "k": int(item.get("kills", 0)) % GOAL, "goal": GOAL})
    return {"statusCode": 200}


def send(api, cid, msg):
    try:
        api.post_to_connection(ConnectionId=cid, Data=json.dumps(msg).encode("utf-8"))
        return True
    except api.exceptions.GoneException:
        table.delete_item(Key={"cid": cid})
    except Exception:
        pass
    return False


def broadcast(api, sender, msg):
    for item in table.scan(ProjectionExpression="cid").get("Items", []):
        if item["cid"] != sender and item["cid"] != WORLD:
            send(api, item["cid"], msg)
