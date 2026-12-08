#!/usr/bin/env bash
set -euo pipefail

export AWS_PROFILE="${AWS_PROFILE:-smp360}"
export AWS_REGION="${AWS_REGION:-eu-central-1}"
export AWS_PAGER=""

NAME=smp360
ROLE="$NAME-ec2"
BACKEND="$NAME-backend"
FRONTEND="$NAME-frontend"
LEGACY_SG="$NAME-ec2"
RDS_SG="$NAME-rds"
GH_USER="$NAME-gh-deployer"
INSTANCE_TYPE=t3.micro
AMI_PARAM=/aws/service/ami-amazon-linux-latest/al2023-ami-kernel-default-x86_64

log() { printf '\n==> %s\n' "$*"; }

sg_id() {
  aws ec2 describe-security-groups --filters "Name=group-name,Values=$1" "Name=vpc-id,Values=$vpc" \
    --query 'SecurityGroups[0].GroupId' --output text
}

ensure_sg() {
  local id
  id=$(sg_id "$1")
  if [[ "$id" == "None" ]]; then
    id=$(aws ec2 create-security-group --group-name "$1" --description "$2" --vpc-id "$vpc" \
      --tag-specifications "ResourceType=security-group,Tags=[{Key=Name,Value=$1}]" \
      --query GroupId --output text)
  fi
  echo "$id"
}

allow() {
  aws ec2 authorize-security-group-ingress --group-id "$1" --ip-permissions "$2" >/dev/null 2>&1 || true
}

revoke() {
  aws ec2 revoke-security-group-ingress --group-id "$1" --ip-permissions "$2" >/dev/null 2>&1 || true
}

instance() {
  aws ec2 describe-instances \
    --filters "Name=tag:Name,Values=$1" "Name=instance-state-name,Values=pending,running,stopping,stopped" \
    --query "Reservations[0].Instances[0].$2" --output text
}

account=$(aws sts get-caller-identity --query Account --output text)
echo "Account: $account  Profile: $AWS_PROFILE  Region: $AWS_REGION"

backend_id=$(instance "$BACKEND" InstanceId)
[[ "$backend_id" != "None" ]] || { echo "$BACKEND not found"; exit 1; }
vpc=$(instance "$BACKEND" VpcId)
subnet=$(instance "$BACKEND" SubnetId)

log "IAM: SSM access for instance role $ROLE"
aws iam attach-role-policy --role-name "$ROLE" \
  --policy-arn arn:aws:iam::aws:policy/AmazonSSMManagedInstanceCore

log "IAM: deploy permissions for $GH_USER"
aws iam put-user-policy --user-name "$GH_USER" --policy-name deploy-ssm --policy-document "$(cat <<JSON
{
  "Version": "2012-10-17",
  "Statement": [
    {
      "Effect": "Allow",
      "Action": "ec2:DescribeInstances",
      "Resource": "*"
    },
    {
      "Effect": "Allow",
      "Action": "ssm:SendCommand",
      "Resource": "arn:aws:ssm:$AWS_REGION::document/AWS-RunShellScript"
    },
    {
      "Effect": "Allow",
      "Action": "ssm:SendCommand",
      "Resource": "arn:aws:ec2:$AWS_REGION:$account:instance/*",
      "Condition": { "StringLike": { "ssm:resourceTag/Name": "$NAME-*" } }
    },
    {
      "Effect": "Allow",
      "Action": "ssm:GetCommandInvocation",
      "Resource": "*"
    }
  ]
}
JSON
)"

log "Security groups"
frontend_sg=$(ensure_sg "$FRONTEND" "Frontend nginx: HTTP from the internet")
backend_sg=$(ensure_sg "$BACKEND" "Backend API: 8080 from frontend only")
rds_sg=$(sg_id "$RDS_SG")
allow "$frontend_sg" '[{"IpProtocol":"tcp","FromPort":80,"ToPort":80,"IpRanges":[{"CidrIp":"0.0.0.0/0"}]}]'
allow "$backend_sg" "[{\"IpProtocol\":\"tcp\",\"FromPort\":8080,\"ToPort\":8080,\"UserIdGroupPairs\":[{\"GroupId\":\"$frontend_sg\"}]}]"
allow "$rds_sg" "[{\"IpProtocol\":\"tcp\",\"FromPort\":5432,\"ToPort\":5432,\"UserIdGroupPairs\":[{\"GroupId\":\"$backend_sg\"}]}]"
echo "frontend $frontend_sg  backend $backend_sg  rds $rds_sg"

log "EC2 $FRONTEND"
frontend_id=$(instance "$FRONTEND" InstanceId)
if [[ "$frontend_id" == "None" ]]; then
  ami=$(aws ssm get-parameter --name "$AMI_PARAM" --query Parameter.Value --output text)
  frontend_id=$(aws ec2 run-instances \
    --image-id "$ami" \
    --instance-type "$INSTANCE_TYPE" \
    --subnet-id "$subnet" \
    --security-group-ids "$frontend_sg" \
    --iam-instance-profile "Name=$ROLE" \
    --associate-public-ip-address \
    --metadata-options HttpTokens=required \
    --tag-specifications "ResourceType=instance,Tags=[{Key=Name,Value=$FRONTEND}]" \
    --user-data "$(cat <<'USERDATA'
#!/bin/bash
set -e
dnf install -y docker
systemctl enable --now docker
mkdir -p /usr/local/lib/docker/cli-plugins
curl -fsSL https://github.com/docker/compose/releases/latest/download/docker-compose-linux-x86_64 -o /usr/local/lib/docker/cli-plugins/docker-compose
chmod +x /usr/local/lib/docker/cli-plugins/docker-compose
mkdir -p /opt/assessment
USERDATA
)" \
    --query 'Instances[0].InstanceId' --output text)
  echo "launched $frontend_id"
fi
aws ec2 wait instance-running --instance-ids "$frontend_id"

log "EC2 $BACKEND: security group $BACKEND only"
aws ec2 modify-instance-attribute --instance-id "$backend_id" --groups "$backend_sg"

log "Waiting for SSM agents"
for id in "$backend_id" "$frontend_id"; do
  for _ in $(seq 1 60); do
    status=$(aws ssm describe-instance-information --filters "Key=InstanceIds,Values=$id" \
      --query 'InstanceInformationList[0].PingStatus' --output text)
    [[ "$status" == "Online" ]] && break
    sleep 10
  done
  echo "$id: $status"
done

log "Elastic IP -> $FRONTEND"
alloc=$(aws ec2 describe-addresses --filters "Name=tag:Name,Values=$FRONTEND,$BACKEND" \
  --query 'Addresses[0].AllocationId' --output text)
if [[ "$alloc" == "None" ]]; then
  alloc=$(aws ec2 allocate-address --domain vpc \
    --tag-specifications "ResourceType=elastic-ip,Tags=[{Key=Name,Value=$FRONTEND}]" \
    --query AllocationId --output text)
fi
aws ec2 associate-address --allocation-id "$alloc" --instance-id "$frontend_id" --allow-reassociation >/dev/null
aws ec2 create-tags --resources "$alloc" --tags "Key=Name,Value=$FRONTEND"
public_ip=$(aws ec2 describe-addresses --allocation-ids "$alloc" --query 'Addresses[0].PublicIp' --output text)

log "Legacy security group $LEGACY_SG"
legacy_sg=$(sg_id "$LEGACY_SG")
if [[ "$legacy_sg" != "None" ]]; then
  revoke "$rds_sg" "[{\"IpProtocol\":\"tcp\",\"FromPort\":5432,\"ToPort\":5432,\"UserIdGroupPairs\":[{\"GroupId\":\"$legacy_sg\"}]}]"
  aws ec2 delete-security-group --group-id "$legacy_sg" && echo "deleted"
else
  echo "not found"
fi

echo
echo "Frontend: $frontend_id  http://$public_ip"
echo "Backend:  $backend_id  $(instance "$BACKEND" PrivateIpAddress):8080 (private)"
echo "Next: run the Deploy workflow."
