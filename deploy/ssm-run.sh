#!/usr/bin/env bash
set -euo pipefail

instance_id="$1"
script_file="$2"
comment="${3:-deploy}"

params=$(jq -Rs '{commands: split("\n"), executionTimeout: ["900"]}' < "$script_file")

command_id=$(aws ssm send-command \
  --instance-ids "$instance_id" \
  --document-name AWS-RunShellScript \
  --comment "$comment" \
  --parameters "$params" \
  --query 'Command.CommandId' --output text)

echo "SSM command $command_id on $instance_id"

for _ in $(seq 1 180); do
  status=$(aws ssm get-command-invocation --command-id "$command_id" --instance-id "$instance_id" \
    --query Status --output text 2>/dev/null || echo Pending)
  case "$status" in
    Pending|InProgress|Delayed) sleep 5 ;;
    *) break ;;
  esac
done

aws ssm get-command-invocation --command-id "$command_id" --instance-id "$instance_id" \
  --query '[StandardOutputContent, StandardErrorContent]' --output text

echo "Status: $status"
[[ "$status" == "Success" ]]
