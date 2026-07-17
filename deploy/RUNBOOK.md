# FinSight Deployment Runbook

How to **view, edit, cancel, and repeat** the FinSight deployment (and reuse the
pattern for a similar app). Companion to [`azure-vm-setup.md`](azure-vm-setup.md)
(first-time setup) and [`provision.sh`](provision.sh) (the automation).

---

## 0. What is deployed

One Azure VM running a Docker Compose stack behind an auto-HTTPS proxy:

```
Internet ─▶ :443 Caddy (Let's Encrypt TLS)
                ├─ /            ─▶ frontend (Angular + nginx)
                └─ /api,/hubs   ─▶ backend :8080 (.NET 10)
                                      │            │
                                  langflow:7860   db:1433 (SQL Server)
```

Containers share a private network; only Caddy's 80/443 are public. Startup is
health-gated and ordered:
`langflow-init → langflow → langflow-keygen → db → backend → frontend → caddy`.

### This deployment's coordinates

| Thing | Value |
|---|---|
| Resource group | `finsight-rg` (region `westeurope`) |
| VM | `finsight-vm`, size `Standard_D2as_v6` (2 vCPU / 8 GB) |
| Public IP / DNS | `20.123.152.107` / `finsight-28330.westeurope.cloudapp.azure.com` |
| App directory on VM | `/opt/finsight` |
| Repo / branch | `github.com/gamaleldin11/FinSight_G` / **`main`** |
| SSH | `ssh -i ~/.ssh/id_rsa azureuser@20.123.152.107` |
| Azure CLI (Windows) | `C:\Program Files\Microsoft SDKs\Azure\CLI2\wbin` (not on PATH) |

> On Windows PowerShell, prepend the az path once per session:
> `$env:Path += ";C:\Program Files\Microsoft SDKs\Azure\CLI2\wbin"`

---

## 1. The full process (how it was built, A–G)

- **A. Dockerize** — `docker-compose.yml`, backend/frontend `Dockerfile`s, `nginx.conf`, `Caddyfile`, `.env.example`, `LangFlow/` scripts. Verified locally with `docker compose up --build`.
- **B. Clean git push** — fresh `git init`, junk/secrets excluded, pushed to `main`.
- **C. Azure login** — `az login --use-device-code`.
- **D. Provision VM** — `az group create`, `az vm create` with `--public-ip-address-dns-name` (free TLS domain) + `--generate-ssh-keys`, then `az vm open-port` 80 & 443.
- **E. Set up box** — install Docker, `git clone -b main`, write `/opt/finsight/.env`.
- **F. Build + launch** — `docker compose up -d --build`; Caddy fetches the Let's Encrypt cert automatically.
- **G. Populate data** — trimmed SQL backup (dropped the huge `DatasetTransactions`), transferred, `RESTORE DATABASE` inside the `db` container.

D–F are automated in [`provision.sh`](provision.sh).

---

## 2. VIEW the deployment

**The live app**
```bash
open https://finsight-28330.westeurope.cloudapp.azure.com
curl https://finsight-28330.westeurope.cloudapp.azure.com/api/health   # full dependency report
```

**From Azure** (Azure CLI)
```bash
az vm show -g finsight-rg -n finsight-vm -d -o table          # state, IP, FQDN
az vm get-instance-view -g finsight-rg -n finsight-vm \
   --query "instanceView.statuses[].displayStatus" -o tsv     # power state
az resource list -g finsight-rg -o table                      # everything created
```
Or the **Azure Portal** → Resource groups → `finsight-rg`. Spend is under
**Cost Management + Billing**.

**Inside the VM**
```bash
ssh -i ~/.ssh/id_rsa azureuser@20.123.152.107
cd /opt/finsight
sudo docker compose ps                          # service status/health
sudo docker compose logs -f backend langflow    # live logs
```

---

## 3. EDIT / update the deployment

**Ship code changes**
```bash
# on your machine
git push origin main
# on the VM
cd /opt/finsight && sudo git pull && sudo docker compose up -d --build
```
Only changed images rebuild; unchanged services keep running.

**Change secrets / config** — edit `/opt/finsight/.env`, then:
```bash
sudo docker compose up -d      # recreates affected containers
```

**Restart / rebuild one service**
```bash
sudo docker compose restart backend
sudo docker compose up -d --build --no-deps backend
```

**Resize the VM** (e.g. more RAM)
```bash
az vm deallocate -g finsight-rg -n finsight-vm
az vm resize     -g finsight-rg -n finsight-vm --size Standard_D4as_v6
az vm start      -g finsight-rg -n finsight-vm
```

---

## 4. CANCEL / stop / tear down

From cheapest/most-reversible to most-permanent:

| Goal | Command | Effect |
|---|---|---|
| Stop the app, keep everything | `sudo docker compose down` *(on VM)* | Containers stop; **data volumes kept**; VM still billed |
| **Pause billing**, keep VM + data | `az vm deallocate -g finsight-rg -n finsight-vm` | No compute charge (~only disk); resume with `az vm start` |
| Wipe app data | `sudo docker compose down -v` *(on VM)* | Deletes DB/LangFlow volumes — **irreversible** |
| **Delete everything** | `az group delete -n finsight-rg --yes` | Removes VM, disk, IP, DNS, NSG — **unrecoverable** |

For a temporary demo: `az vm deallocate` when idle to save money; `az group delete`
to cancel it all.

---

## 5. REPEAT for a similar app

The recipe is reusable. Keep the steps; change only the app-specific bits.

**Reusable steps** (see [`provision.sh`](provision.sh)): create RG → `az vm create`
with a DNS label → open 80/443 → install Docker → `git clone -b main` → write
`.env` → `docker compose up -d --build` → Caddy auto-TLS.

**Change per app**
- Repo URL and its `docker-compose.yml` / `Dockerfile`s
- `.env` secrets and `DOMAIN` (a new DNS label)
- The service list in compose (FinSight = SQL + LangFlow + API + SPA; another app may be just API + DB)

**Gotchas learned here — carry these forward**
1. **VM size on trial subscriptions:** B-series is often blocked everywhere
   (`NotAvailableForSubscription`). Find an allowed size:
   ```bash
   az vm list-skus -l westeurope --size Standard_D2as_v6 --all \
      --query "[?name=='Standard_D2as_v6'].restrictions" -o json   # empty [] = usable
   ```
   D-/F-series **v6/v7** worked; westeurope was enabled for the account.
2. **Azure CLI "content already consumed" bug** masks the real error — read the
   **top** of the command output for the true ARM message (e.g. `SkuNotAvailable`).
   Using `--no-wait` on `az vm create` can surface the underlying error too.
3. **`git clone -b main`** explicitly — a repo's default branch may be a different
   one (here the default is `complete-local-code`, not the deployable `main`).
4. **Large DB/data transfers to the VM:** direct `scp` of multi-GB files resets.
   **Shrink first** (trim unneeded tables, `DBCC SHRINKDATABASE`) and/or **chunk**
   the file with retries, then reassemble on the VM.
5. **Free TLS domain:** `--public-ip-address-dns-name <label>` gives
   `<label>.<region>.cloudapp.azure.com`, which Let's Encrypt trusts — no domain
   purchase, no manual DNS record.
6. **App-specific (LangFlow):** pin a **known-good version** (1.10.1 — `latest`/2.0
   crash-loops + blocks the API), supply a valid **Fernet** `LANGFLOW_SECRET_KEY`,
   and **mint the backend's API key at runtime** (`langflow-keygen`) rather than
   hard-coding one.

---

## 6. Outstanding for this deployment

- Add `https://finsight-28330.westeurope.cloudapp.azure.com` to the **Google OAuth**
  client's *Authorized JavaScript origins* (for Google sign-in).
- Consider setting **`main`** as the repo's default branch (GitHub → Settings → Branches).
- Lock down the open `POST /api/Account/admin` dev endpoint before real use.
- Rotate any secrets shared during setup (see the exposed GitHub PAT).
