#!/usr/bin/env bash
set -uo pipefail

export AWS_PROFILE="${AWS_PROFILE:-smp360}"
export AWS_REGION="${AWS_REGION:-eu-central-1}"
export AWS_PAGER=""

NAME=smp360
INSTANCE_TAGS=(smp360-frontend smp360-backend)
DB_ID=smp360-db
ECR_REPOS=(assessment-backend assessment-frontend)
GH_USER=smp360-gh-deployer
FINAL_SNAPSHOT="${FINAL_SNAPSHOT:-0}"

log() { printf '\n==> %s\n' "$*"; }

account=$(aws sts get-caller-identity --query Account --output text) || exit 1
echo "Account: $account  Profile: $AWS_PROFILE  Region: $AWS_REGION"
echo "Will delete: EC2 ${INSTANCE_TAGS[*]}, Elastic IP, RDS $DB_ID (final snapshot: $FINAL_SNAPSHOT),"
echo "security groups $NAME-frontend/$NAME-backend/$NAME-ec2/$NAME-rds, key pair $NAME-ec2, IAM role/profile $NAME-ec2,"
echo "IAM user $GH_USER, ECR repos ${ECR_REPOS[*]} (with all images)."
read -r -p "Type 'delete' to continue: " answer
[[ "$answer" == "delete" ]] || { echo "Aborted."; exit 1; }

log "RDS $DB_ID"
if aws rds describe-db-instances --db-instance-identifier "$DB_ID" >/dev/null 2>&1; then
  if [[ "$FINAL_SNAPSHOT" == "1" ]]; then
    snapshot_args=(--final-db-snapshot-identifier "$DB_ID-final-$(date +%Y%m%d%H%M)")
  else
    snapshot_args=(--skip-final-snapshot)
  fi
  aws rds delete-db-instance --db-instance-identifier "$DB_ID" "${snapshot_args[@]}" --delete-automated-backups \
    --query 'DBInstance.DBInstanceStatus' --output text
else
  echo "not found"
fi

log "EC2 ${INSTANCE_TAGS[*]}"
instance_tags=$(IFS=,; echo "${INSTANCE_TAGS[*]}")
instance_ids=$(aws ec2 describe-instances \
  --filters "Name=tag:Name,Values=$instance_tags" "Name=instance-state-name,Values=pending,running,stopping,stopped" \
  --query 'Reservations[].Instances[].InstanceId' --output text)
if [[ -n "$instance_ids" ]]; then
  aws ec2 terminate-instances --instance-ids $instance_ids --query 'TerminatingInstances[].InstanceId' --output text
else
  echo "not found"
fi

log "Elastic IP"
for alloc in $(aws ec2 describe-addresses --filters "Name=tag:Name,Values=$instance_tags" --query 'Addresses[].AllocationId' --output text); do
  assoc=$(aws ec2 describe-addresses --allocation-ids "$alloc" --query 'Addresses[0].AssociationId' --output text)
  [[ "$assoc" != "None" ]] && aws ec2 disassociate-address --association-id "$assoc"
  aws ec2 release-address --allocation-id "$alloc" && echo "released $alloc"
done

if [[ -n "$instance_ids" ]]; then
  log "Waiting for EC2 termination"
  aws ec2 wait instance-terminated --instance-ids $instance_ids && echo "terminated"
fi

if aws rds describe-db-instances --db-instance-identifier "$DB_ID" >/dev/null 2>&1; then
  log "Waiting for RDS deletion (5-10 min)"
  aws rds wait db-instance-deleted --db-instance-identifier "$DB_ID" && echo "deleted"
fi

log "Security groups"
for sg_name in "$NAME-rds" "$NAME-backend" "$NAME-frontend" "$NAME-ec2"; do
  sg_id=$(aws ec2 describe-security-groups --filters "Name=group-name,Values=$sg_name" --query 'SecurityGroups[0].GroupId' --output text 2>/dev/null)
  if [[ -n "$sg_id" && "$sg_id" != "None" ]]; then
    for _ in 1 2 3 4 5 6; do
      aws ec2 delete-security-group --group-id "$sg_id" 2>/dev/null && { echo "deleted $sg_name"; break; }
      sleep 10
    done
  else
    echo "$sg_name not found"
  fi
done

log "Key pair $NAME-ec2"
aws ec2 delete-key-pair --key-name "$NAME-ec2" && echo "deleted"
rm -f "$HOME/.ssh/$NAME-ec2.pem"

log "IAM role and instance profile $NAME-ec2"
aws iam remove-role-from-instance-profile --instance-profile-name "$NAME-ec2" --role-name "$NAME-ec2" 2>/dev/null
aws iam delete-instance-profile --instance-profile-name "$NAME-ec2" 2>/dev/null && echo "instance profile deleted"
for policy in $(aws iam list-attached-role-policies --role-name "$NAME-ec2" --query 'AttachedPolicies[].PolicyArn' --output text 2>/dev/null); do
  aws iam detach-role-policy --role-name "$NAME-ec2" --policy-arn "$policy"
done
aws iam delete-role --role-name "$NAME-ec2" 2>/dev/null && echo "role deleted"

log "IAM user $GH_USER"
for key in $(aws iam list-access-keys --user-name "$GH_USER" --query 'AccessKeyMetadata[].AccessKeyId' --output text 2>/dev/null); do
  aws iam delete-access-key --user-name "$GH_USER" --access-key-id "$key"
done
for policy in $(aws iam list-user-policies --user-name "$GH_USER" --query 'PolicyNames[]' --output text 2>/dev/null); do
  aws iam delete-user-policy --user-name "$GH_USER" --policy-name "$policy"
done
for policy in $(aws iam list-attached-user-policies --user-name "$GH_USER" --query 'AttachedPolicies[].PolicyArn' --output text 2>/dev/null); do
  aws iam detach-user-policy --user-name "$GH_USER" --policy-arn "$policy"
done
aws iam delete-user --user-name "$GH_USER" 2>/dev/null && echo "user deleted"

for repo in "${ECR_REPOS[@]}"; do
  log "ECR $repo"
  aws ecr delete-repository --repository-name "$repo" --force --query 'repository.repositoryName' --output text 2>/dev/null || echo "not found"
done

log "Remaining resources check"
aws ec2 describe-instances --filters "Name=tag:Name,Values=$instance_tags" "Name=instance-state-name,Values=pending,running,stopping,stopped" --query 'Reservations[].Instances[].InstanceId' --output text
aws ec2 describe-addresses --filters "Name=tag:Name,Values=$instance_tags" --query 'Addresses[].PublicIp' --output text
aws rds describe-db-instances --query "DBInstances[?DBInstanceIdentifier=='$DB_ID'].DBInstanceIdentifier" --output text
aws ec2 describe-security-groups --filters "Name=group-name,Values=$NAME-frontend,$NAME-backend,$NAME-ec2,$NAME-rds" --query 'SecurityGroups[].GroupName' --output text
echo "Done. Empty lines above mean nothing is left."
echo "Also consider: gh workflow disable deploy.yml && for s in AWS_ACCESS_KEY_ID AWS_SECRET_ACCESS_KEY; do gh secret delete $s; done"
