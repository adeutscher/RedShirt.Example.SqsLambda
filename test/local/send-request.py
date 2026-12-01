#!/usr/bin/env python3
"""
Send a sample SQS batch to the Lambda running under test/local/docker-compose.yaml
and print the response.

The batch holds one record over MESSAGEHANDLER__MAXBODYLENGTH, so the response
should list exactly that record under batchItemFailures.
"""

import json
import sys
import urllib.request
import uuid

URL = "http://localhost:9000/2015-03-31/functions/function/invocations"


def record(body):
    return {
        "messageId": str(uuid.uuid4()),
        "body": body,
        "eventSource": "aws:sqs",
    }


def main():
    records = [
        record(json.dumps("Hello World")),
        record(json.dumps({"greeting": "Hello again"})),
        # Longer than MESSAGEHANDLER__MAXBODYLENGTH in docker-compose.yaml, so it fails.
        record("x" * 2000),
    ]
    for r in records:
        print(f"Sent {r['messageId']} ({len(r['body'])} characters)")

    request = urllib.request.Request(
        URL,
        data=json.dumps({"Records": records}).encode(),
        headers={"Content-Type": "application/json"},
    )
    with urllib.request.urlopen(request) as response:
        result = json.load(response)

    print(json.dumps(result, indent=2))

    failed = {f["itemIdentifier"] for f in result.get("batchItemFailures") or []}
    expected = {records[-1]["messageId"]}
    if failed != expected:
        print(f"Expected failures {sorted(expected)}, got {sorted(failed)}", file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
