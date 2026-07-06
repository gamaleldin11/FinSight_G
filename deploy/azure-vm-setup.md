# Deploying FinSight to an Azure VM

FinSight runs as a single Docker Compose stack (SQL Server + LangFlow + .NET API
+ Angular/nginx + Caddy TLS). This guide provisions an **always-on** Ubuntu VM
and deploys it live over HTTPS.

## Cost summary

| Resource | Choice | Always-on / 30 days |
|---|---|---|
| VM | Standard_B2ms (2 vCPU / 8 GB) | ~$60 |
| OS disk (Std SSD, 64 GB) | | ~$5 |
| Static public IP | | ~$3.6 |
| **Total** | | **≈ $69** — inside the $200 / 30-day credit |

The $200 credit is valid for **30 days**; unused credit expires. After the trial,
always-on continues at ~$69/mo pay-as-you-go. To stop paying while idle:
`az vm deallocate -g finsight-rg -n finsight-vm` (and `az vm start` to resume).

## Prerequisites

- Azure CLI installed and logged in: `az login`
- A domain name you control (to point at the VM for HTTPS)
- The repo pushed to `https://github.com/gamaleldin11/FinSight_G`

## 1. Provision the VM

From this repo on your workstation (Git Bash / WSL / Linux / macOS):

```bash
bash deploy/provision.sh
```

This creates resource group `finsight-rg`, a `Standard_B2ms` VM, opens ports
80/443/22, installs Docker, and prints the public IP + next steps. Override any
default inline, e.g. `LOCATION=eastus VM_SIZE=Standard_B4ms bash deploy/provision.sh`.

## 2. Point DNS

Create an **A record** for your domain → the VM's public IP. Wait for it to
resolve (`nslookup your-domain`) before starting Caddy, or cert issuance fails.

## 3. Deploy on the VM

```bash
ssh azureuser@<vm-ip>
git clone https://github.com/gamaleldin11/FinSight_G.git finsight && cd finsight
cp .env.example .env
nano .env          # set DOMAIN, ACME_EMAIL, and every secret (see below)
docker compose up -d --build
```

Required `.env` values (see `.env.example` for the full list): `DOMAIN`,
`ACME_EMAIL`, `MSSQL_SA_PASSWORD` (strong), `JWT_SECRET`, `GROQ_API_KEY`,
`NIXTLA_API_KEY`, `EMAIL_PASSWORD`, `LANGFLOW_SECRET_KEY` (**must be a valid
Fernet key** — generation command is in `.env.example`), `WEBHOOK_SECRET`,
`ITI_GATEWAY_API_KEY`. Keep `ASPNETCORE_ENVIRONMENT=Production`. The LangFlow API
key the backend uses is **minted automatically** by the `langflow-keygen` service.

## 4. Verify

```bash
docker compose ps                       # all services Up / healthy
docker compose logs -f backend langflow # migrations applied, 3 flows loaded
```

Then browse `https://<your-domain>`. Finally, add `https://<your-domain>` to the
Google OAuth client's **Authorized JavaScript origins** (Google Cloud Console) so
Google login works.

## Startup order (handled automatically)

`langflow-init` (injects flow secrets + normalizes component code) → `langflow`
(1.10.1, loads 3 flows, healthy) → `langflow-keygen` (mints the backend's API
key) → `db` (healthy) → `backend` (EF migrate + seed, healthy) → `frontend` →
`caddy` (issues TLS cert). Enforced via `depends_on` conditions + healthchecks,
so a single `docker compose up -d` brings everything online in the right sequence.

## Operations

```bash
docker compose pull && docker compose up -d --build   # update
docker compose down                                   # stop (keeps data volumes)
docker compose down -v                                # stop + wipe DB/langflow data
az vm deallocate -g finsight-rg -n finsight-vm        # pause billing
az group delete -n finsight-rg --yes                  # delete everything
```

Data persists in named volumes (`mssql-data`, `langflow-data`, `caddy-data`)
across restarts.
