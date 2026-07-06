#!/usr/bin/env bash
# =============================================================================
# FinSight — provision an always-on Azure VM and deploy the full stack.
#
# Run this from your workstation with the Azure CLI logged in (`az login`).
# It creates an Ubuntu VM, opens 80/443/22, installs Docker, then leaves you a
# one-liner to finish deployment on the box. Idempotent-ish: re-running with the
# same names reuses the resource group.
#
# Cost: B2ms (2 vCPU / 8 GB) always-on ≈ $69/mo — fits the $200/30-day credit.
# To pause billing when idle:   az vm deallocate -g $RG -n $VM
# To resume:                    az vm start      -g $RG -n $VM
# To tear everything down:      az group delete   -n $RG --yes --no-wait
# =============================================================================
set -euo pipefail

# ---- Config (override via environment) --------------------------------------
RG="${RG:-finsight-rg}"
LOCATION="${LOCATION:-westeurope}"
VM="${VM:-finsight-vm}"
VM_SIZE="${VM_SIZE:-Standard_B2ms}"        # 2 vCPU / 8 GB
ADMIN="${ADMIN:-azureuser}"
IMAGE="${IMAGE:-Ubuntu2204}"
REPO_URL="${REPO_URL:-https://github.com/gamaleldin11/FinSight_G.git}"
# Free Azure-provided public DNS name label -> <label>.<location>.cloudapp.azure.com
# (Let's Encrypt issues certs for it, so Caddy HTTPS works with no domain purchase
# and no manual DNS records). Must be globally unique within the region.
DNS_LABEL="${DNS_LABEL:-finsight-$RANDOM}"

echo "==> Resource group $RG ($LOCATION)"
az group create -n "$RG" -l "$LOCATION" -o none

echo "==> Creating VM $VM ($VM_SIZE) with DNS label '$DNS_LABEL' — generates SSH keys if absent"
az vm create \
  -g "$RG" -n "$VM" \
  --image "$IMAGE" \
  --size "$VM_SIZE" \
  --admin-username "$ADMIN" \
  --generate-ssh-keys \
  --public-ip-sku Standard \
  --public-ip-address-dns-name "$DNS_LABEL" \
  --os-disk-size-gb 64 \
  -o table

echo "==> Opening ports 80, 443 (22 is opened by default)"
az vm open-port -g "$RG" -n "$VM" --port 80  --priority 900 -o none
az vm open-port -g "$RG" -n "$VM" --port 443 --priority 910 -o none

IP="$(az vm show -g "$RG" -n "$VM" -d --query publicIps -o tsv)"
FQDN="$(az vm show -g "$RG" -n "$VM" -d --query fqdns -o tsv)"
echo "==> VM public IP: $IP"
echo "==> VM public DNS (use as DOMAIN): $FQDN"

echo "==> Installing Docker Engine + compose plugin on the VM"
az vm run-command invoke \
  -g "$RG" -n "$VM" \
  --command-id RunShellScript \
  --scripts "curl -fsSL https://get.docker.com | sh && usermod -aG docker $ADMIN && systemctl enable --now docker" \
  -o none

cat <<EOF

============================================================================
VM is ready.
  Public IP : $IP
  Public DNS: $FQDN   <-- use this as DOMAIN (free, TLS-capable, no A record needed)

NEXT STEPS
----------
1. SSH in and deploy:
     ssh $ADMIN@$IP
     git clone -b main $REPO_URL finsight && cd finsight
     cp .env.example .env
     nano .env            # set DOMAIN=$FQDN, ACME_EMAIL, and all secrets
     docker compose up -d --build

2. Watch it come up (order: langflow-init -> langflow -> keygen -> db -> backend -> frontend -> caddy):
     docker compose ps
     docker compose logs -f backend langflow

3. Browse:  https://$FQDN
   Add https://$FQDN to the Google OAuth "Authorized JavaScript origins".

Billing controls:
     az vm deallocate -g $RG -n $VM   # stop paying compute when idle
     az vm start      -g $RG -n $VM   # resume
     az group delete  -n $RG --yes    # remove everything
============================================================================
EOF
