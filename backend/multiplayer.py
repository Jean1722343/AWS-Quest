import json
import os
import time

import boto3

table = boto3.resource("dynamodb").Table(os.environ["TABLE"])
FIELDS = {"x": float, "z": float, "r": float, "a": int, "e": int, "l": int, "c": int}
WORLD = "__world__"   # contador del incidente global (misión en equipo)
GOAL = 150
ROOMS = ["nubaria-1", "nubaria-2", "nubaria-3", "nubaria-4"]   # salas: cada una es un mundo compartido aparte
DEFAULT_ROOM = ROOMS[0]


def handler(event, context):
    rc = event["requestContext"]
    cid = rc["connectionId"]
    route = rc["routeKey"]
    api = boto3.client("apigatewaymanagementapi", endpoint_url="https://%s/%s" % (rc["domainName"], rc["stage"]))

    if route == "$connect":
        table.put_item(Item={"cid": cid, "room": DEFAULT_ROOM, "ttl": int(time.time()) + 7200})
        return {"statusCode": 200}
    if route == "$disconnect":
        room = room_of(cid)
        table.delete_item(Key={"cid": cid})
        broadcast(api, cid, {"t": "leave", "id": cid}, room)
        announce_count(api, room)
        return {"statusCode": 200}

    try:
        body = json.loads(event.get("body") or "{}")
    except ValueError:
        return {"statusCode": 400}
    if not isinstance(body, dict):
        return {"statusCode": 400}

    action = body.get("action")
    room = body.get("room") if body.get("room") in ROOMS else None
    if action == "join":
        # Cambiar de sala: los demás de la sala anterior dejan de verte
        new_room = room or DEFAULT_ROOM
        old_room = room_of(cid)
        table.update_item(Key={"cid": cid}, UpdateExpression="SET room = :r", ExpressionAttributeValues={":r": new_room})
        if old_room != new_room:
            broadcast(api, cid, {"t": "leave", "id": cid}, old_room)
            announce_count(api, old_room)
        announce_count(api, new_room)
        send(api, cid, {"t": "rooms", "list": room_counts()})
        return {"statusCode": 200}
    if action == "rooms":
        send(api, cid, {"t": "rooms", "list": room_counts()})
        return {"statusCode": 200}
    room = room or room_of(cid)
    if action == "move":
        msg = {"t": "move", "id": cid, "n": str(body.get("n", ""))[:16]}
        for key, cast in FIELDS.items():
            try:
                value = cast(body.get(key, 0))
            except (TypeError, ValueError):
                value = 0
            msg[key] = max(-1000, min(1000, value))
        broadcast(api, cid, msg, room)
    elif action == "event":
        broadcast(api, cid, {"t": "event", "msg": str(body.get("msg", ""))[:120]}, room)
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


def connections():
    items = table.scan(ProjectionExpression="cid, room").get("Items", [])
    return [i for i in items if i["cid"] != WORLD]


def room_of(cid):
    item = table.get_item(Key={"cid": cid}).get("Item") or {}
    return item.get("room", DEFAULT_ROOM)


def room_counts():
    counts = {r: 0 for r in ROOMS}
    for item in connections():
        r = item.get("room", DEFAULT_ROOM)
        if r in counts:
            counts[r] += 1
    return [{"room": r, "players": counts[r]} for r in ROOMS]


def announce_count(api, room):
    """Avisa a todos los de la sala cuántos jugadores hay (el juego ajusta la dificultad)."""
    n = sum(1 for i in connections() if i.get("room", DEFAULT_ROOM) == room)
    broadcast(api, None, {"t": "roomcount", "room": room, "players": n}, room)


def broadcast(api, sender, msg, room=None):
    """Envía a todos (room=None) o solo a los jugadores de una sala."""
    for item in connections():
        if item["cid"] == sender:
            continue
        if room is not None and item.get("room", DEFAULT_ROOM) != room:
            continue
        send(api, item["cid"], msg)
