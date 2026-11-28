# VoxSpend Deployment Guide

This guide covers deploying VoxSpend to production using:
- **Azure Container Instances** (API) — *or see [AZURE-WEBAPP-SETUP.md](AZURE-WEBAPP-SETUP.md) for deploying to Azure App Service*
- **Supabase** (PostgreSQL Database) 
- **Cloudflare Pages** (Frontend)

## 🏗️ Architecture Overview

```
Frontend (Cloudflare Pages) ← HTTPS → API (Azure Container) ← PostgreSQL → Supabase
```

## 📋 Prerequisites

1. **Azure Account** with free subscription
2. **Supabase Account** (free tier)
3. **Cloudflare Account** (free tier)
4. **GitHub Repository** (for Cloudflare Pages deployment)

## 🗄️ Step 1: Set up Supabase Database

1. **Create Project**:
   - Go to [supabase.com](https://supabase.com)
   - Click "New Project"
   - Choose organization and create project
   - Wait for database to initialize (2-3 minutes)

2. **Get Connection Details**:
   - Go to Settings → Database
   - Copy the connection string:
   ```
   postgresql://postgres:[YOUR-PASSWORD]@[PROJECT-REF].supabase.co:5432/postgres
   ```

3. **Configure Database** (Optional):
   - Go to SQL Editor
   - Run any custom schemas if needed
   - The app will auto-create tables on first run

## 🐳 Step 2: Deploy API to Azure Container Instances

### 2.1 Build and Push Docker Image

1. **Login to Azure CLI**:
   ```bash
   az login
   az acr login --name voxspendregistry
   ```

2. **Create Container Registry** (if needed):
   ```bash
   az group create --name voxspend-rg --location eastus
   az acr create --resource-group voxspend-rg --name voxspendregistry --sku Basic
   ```

3. **Build and Push Image**:
   ```bash
   # Build the image
   docker build -t voxspend-api .
   
   # Tag for Azure Container Registry
   docker tag voxspend-api voxspendregistry.azurecr.io/voxspend-api:latest
   
   # Push to registry
   docker push voxspendregistry.azurecr.io/voxspend-api:latest
   ```

### 2.2 Create Container Instance

1. **Create container instance**:
   ```bash
   az container create \
     --resource-group voxspend-rg \
     --name voxspend-api \
     --image voxspendregistry.azurecr.io/voxspend-api:latest \
     --cpu 1 \
     --memory 1 \
     --registry-login-server voxspendregistry.azurecr.io \
     --registry-username voxspendregistry \
     --registry-password <ACR_PASSWORD> \
     --dns-name-label voxspend-demo \
     --ports 8080 \
     --environment-variables \
       DATABASE_URL="postgresql://postgres:[PASSWORD]@[PROJECT-REF].supabase.co:5432/postgres" \
       JWT_SECRET="your-super-secret-jwt-key-at-least-32-characters-long" \
       OPENROUTER_API_KEY="your-openrouter-api-key" \
       DEEPGRAM_API_KEY="your-deepgram-api-key" \
       GOOGLE_CLIENT_ID="your-google-client-id" \
       GOOGLE_CLIENT_SECRET="your-google-client-secret" \
       MICROSOFT_CLIENT_ID="your-microsoft-client-id" \
       MICROSOFT_CLIENT_SECRET="your-microsoft-client-secret" \
       FRONTEND_URL="https://voxspend.pages.dev" \
       ASPNETCORE_ENVIRONMENT="Production"
   ```

2. **Get Public URL**:
   ```bash
   az container show --resource-group voxspend-rg --name voxspend-api --query ipAddress.fqdn
   ```
   
   Your API will be available at: `https://voxspend-demo.eastus.azurecontainer.io:8080`

## 🌐 Step 3: Deploy Frontend to Cloudflare Pages

### 3.1 Create the Pages project

1. **Connect Repository**:
   - In the [Cloudflare dashboard](https://dash.cloudflare.com), go to Workers & Pages → Create → Pages → Connect to Git
   - Select this GitHub repository and the production branch (`master`)

2. **Build settings**:

   | Setting | Value |
   |---------|-------|
   | Framework preset | `React (Vite)` |
   | Root directory | `voxspend.client` |
   | Build command | `npm run build` |
   | Build output directory | `dist` |

3. **Environment variables** (Settings → Variables and Secrets, Production). Vite inlines `VITE_*` values at build time, so redeploy after changing them:

   | Name | Value |
   |------|-------|
   | `VITE_API_BASE_URL` | `https://voxspend-demo.eastus.azurecontainer.io:8080/api` |
   | `NODE_VERSION` | `22` |
   | `VITE_SENTRY_DSN` | *(optional)* |

4. **Deploy**:
   - Click "Save and Deploy"
   - Your app will be available at: `https://voxspend.pages.dev` (or `https://<project-name>.pages.dev`)

### 3.2 Routing and headers

- `voxspend.client/public/_redirects` sends every path to `index.html` so client-side routes (e.g. `/login`, `/assistant`) survive a reload
- `voxspend.client/public/_headers` caches the fingerprinted `/assets/*` files forever and adds basic security headers

### 3.3 Point the API at the new origin

The API only accepts the frontend origins it knows about. If the Pages URL is not `voxspend.pages.dev` / `voxspend-demo.pages.dev`, or you add a custom domain:
- Set `FRONTEND_URL` on the API (added to the CORS allow-list)
- Add the host to `OAuth:AllowedRedirectHosts` and the origin to `Cors:AllowedOrigins` (e.g. `OAuth__AllowedRedirectHosts__0`, `Cors__AllowedOrigins__0` env vars)
- Add the new URL as an authorized origin / redirect URI in the Google and Microsoft OAuth apps

Preview deployments (`<hash>.voxspend.pages.dev`) are deliberately **not** allowed: a wildcard origin combined with credentialed CORS would let anyone's deployment call the API as a signed-in user.

## 🔐 Step 4: Configure API Keys

### 4.1 Required API Keys

1. **OpenRouter** (Free tier available):
   - Sign up at [openrouter.ai](https://openrouter.ai)
   - Get API key from dashboard
   - Free models available (like `deepseek/deepseek-r1:free`)

2. **Deepgram** (Optional - for voice features):
   - Sign up at [deepgram.com](https://deepgram.com)
   - Get API key from dashboard
   - $200 free credits included

3. **Google OAuth** (Optional - for social login):
   - Go to [Google Cloud Console](https://console.cloud.google.com)
   - Create a **Web application** OAuth 2.0 Client ID
   - Add authorized JavaScript origins: `https://<your-frontend-domain>` (e.g. `https://voxspend.pages.dev`)
   - Add authorized redirect URI: `https://<your-frontend-domain>/login`
   - Set `GOOGLE_CLIENT_ID` and `GOOGLE_CLIENT_SECRET` on the API

4. **Microsoft OAuth** (Optional - for social login):
   - Go to [Microsoft Entra ID → App registrations](https://portal.azure.com/) and create a new registration
   - Supported account types: **Accounts in any organizational directory (Multitenant) and personal Microsoft accounts**
   - Platform / Redirect URI: **Web** → `https://<your-frontend-domain>/login`
   - Create a client secret under **Certificates & secrets** (copy the **Value**)
   - Ensure Microsoft Graph **Delegated** permissions include `User.Read`, `openid`, `profile`, `email`
   - Set `MICROSOFT_CLIENT_ID` and `MICROSOFT_CLIENT_SECRET` on the API

### 4.2 Update Container Environment Variables

```bash
az container update \
  --resource-group voxspend-rg \
  --name voxspend-api \
  --set environmentVariables[0].name=OPENROUTER_API_KEY \
  --set environmentVariables[0].value="your-actual-api-key"
```

## 🎯 Step 5: Test Deployment

1. **Test API Health**:
   ```bash
   curl https://voxspend-demo.eastus.azurecontainer.io:8080/healthcheck
   ```

2. **Test Frontend**:
   - Visit your Cloudflare Pages URL
   - Try creating an account
   - Test basic functionality

3. **Test Database Connection**:
   - Check Supabase logs for connections
   - Verify demo data was seeded

## 💰 Cost Breakdown (Free Tiers)

- **Azure Container Instances**: 60 vCPU-minutes/day free
- **Supabase**: 500MB database, 2 concurrent connections
- **Cloudflare Pages**: Unlimited bandwidth and requests for static assets, 500 builds/month
- **Total Monthly Cost**: $0 (within free tier limits)

## 🔧 Maintenance & Monitoring

### Update Deployment
```bash
# Rebuild and push new image
docker build -t voxspend-api .
docker tag voxspend-api voxspendregistry.azurecr.io/voxspend-api:latest
docker push voxspendregistry.azurecr.io/voxspend-api:latest

# Restart container to pull latest image
az container restart --resource-group voxspend-rg --name voxspend-api
```

### Monitor Resources
```bash
# Check container status
az container show --resource-group voxspend-rg --name voxspend-api

# View logs
az container logs --resource-group voxspend-rg --name voxspend-api
```

### Database Monitoring
- Monitor database usage in Supabase dashboard
- Set up alerts for connection limits
- Review query performance

## 🚨 Troubleshooting

### Common Issues

1. **Container not starting**:
   - Check environment variables are set correctly
   - Verify database connection string
   - Check container logs: `az container logs --resource-group voxspend-rg --name voxspend-api`

2. **Frontend can't connect to API**:
   - Verify CORS settings in API allow your Cloudflare Pages domain (`FRONTEND_URL` / `Cors:AllowedOrigins`)
   - Check `VITE_API_BASE_URL` in the Pages project variables (and redeploy after changing it)
   - Ensure container is running and healthy

3. **Users are signed out on every page reload (Safari, or browsers blocking third-party cookies)**:
   - The SPA keeps the access token in memory only and restores it on reload from the HTTP-only refresh cookie
   - With the frontend on Cloudflare Pages and the API on Azure, that cookie belongs to another site (`SameSite=None`), and Safari ITP / third-party-cookie blocking drops it
   - Fix: serve the API from a subdomain of the frontend's domain (e.g. `api.example.com` next to `app.example.com`) and set `Auth:RefreshCookieSameSite=Lax`

4. **Database connection failed**:
   - Verify Supabase project is active
   - Check connection string format
   - Ensure IP isn't blocked (Supabase allows all by default)

### Useful Commands

```bash
# View container details
az container show --resource-group voxspend-rg --name voxspend-api

# Update environment variables
az container update --resource-group voxspend-rg --name voxspend-api --set environmentVariables[0].name=NEW_VAR --set environmentVariables[0].value=new_value

# Delete resources (cleanup)
az group delete --name voxspend-rg --yes
```

## 🎉 Demo Access

Once deployed, you can access the demo with:
- **URL**: Your Cloudflare Pages URL
- **Demo Account**: The app auto-creates demo data on first run
- **Login**: Use the demo@voxspend.com account or create new accounts

---

**Need help?** Check the logs, verify environment variables, and ensure all services are running healthy.