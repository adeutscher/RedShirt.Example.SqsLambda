# RedShirt.Example.SqsLambda

Template example of an AWS Lambda configured to react to an SQS queue.

Features over baseline AWS template:

* Dependency injection scaffolding
* Environment variable-based configuration
* Multi-threading
* Batch failure handling

# Initialisation

To change the namespace of the Lambda en-masse for your purposes, use the `init-repo.sh` script:

```bash
bash init-repo.sh New.Namespace.Here
```

# Configuration

Settings come from environment variables. A double underscore separates sections, and names are not case
sensitive, so `HANDLER__MAXCONCURRENCY` sets `Handler:MaxConcurrency`.

| Variable                             | Default   | Purpose                                                             |
|--------------------------------------|-----------|---------------------------------------------------------------------|
| `LOGLEVEL`                           | `Warning` | Minimum log level (`Trace`, `Debug`, `Information`, etc).           |
| `LOGFORMAT`                          | `Json`    | `Json` for CloudWatch Logs Insights, or `Text` for reading locally. |
| `HANDLER__MAXCONCURRENCY`            | `10`      | Most records processed at the same time.                            |
| `HANDLER__TIMEOUTBUFFERMILLISECONDS` | `1000`    | Time kept back before the Lambda deadline to stop processing.       |
| `MESSAGEHANDLER__MAXBODYLENGTH`      | `0`       | Example setting: longest body accepted. `0` means no limit.         |

When the timeout buffer is reached, in-flight records are cancelled and records not yet started are skipped. Both are
returned as batch item failures, so only those records are retried. Message handlers should honour the
`CancellationToken` they are given for this to work.

The event source mapping must have `ReportBatchItemFailures` turned on (`FunctionResponseTypes` in CloudFormation or
SAM). Without it, SQS ignores the batch item failures in the response.

`MessageHandlerOptions` in the Core project shows how to bind a configuration section to options. Replace it with your
own settings.

# Local Testing

Start the Lambda in the AWS runtime interface emulator, then send it a sample batch:

```bash
docker compose -f test/local/docker-compose.yaml up --build -d
```

```bash
python3 test/local/send-request.py
```

The batch includes one record over the local `MESSAGEHANDLER__MAXBODYLENGTH`, so the response should list exactly that
record under `batchItemFailures`. The script exits non-zero if it does not. Set `TESTS_ENABLE=0` to skip tests in the
image build.

# CI

The GitHub Actions workflow (`.github/workflows/build.yml`) runs the scripts in `scripts/cicd/` in order. Each script
can also be run locally from any directory:

| Script            | Purpose                                                                   |
|-------------------|---------------------------------------------------------------------------|
| `lint.sh`         | Whitespace and conflict markers, plus `hadolint` on the Dockerfile.       |
| `scan.sh`         | `gitleaks` secret detection and a NuGet vulnerable package audit.         |
| `build.sh`        | Restore, build, and test with coverage (`-p` runs test apps in parallel). |
| `docker-build.sh` | Build the image (tests run in the build stage).                           |
| `docker-test.sh`  | Check the image CMD names the handler and the handler assembly exists.    |
| `scan-image.sh`   | `trivy` HIGH/CRITICAL gate on the built image.                            |

Local runs need `dotnet-coverage`, `gitleaks`, and `trivy` (`hadolint` is optional). Reports land in `artifacts/`.

Reviewed exceptions to the image scan live in `trivy-policy.rego`, each with its reasoning.

# References

* https://github.com/serilog/serilog-extensions-logging
* https://docs.aws.amazon.com/lambda/latest/dg/services-sqs-errorhandling.html