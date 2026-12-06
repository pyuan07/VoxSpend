# Azure Web App Deployment Guide

## 🚀 Quick Setup (5 minutes)

### 1. Create Azure Web App

```bash
# Login to Azure
az login

# Create resource group
az group create --name voxspend-rg --location eastus

# Create App Service Plan (Free tier)
az appservice plan create --name voxspend-plan --resource-group voxspend-rg --sku F1 --is-linux false

# Create Web App
az webapp create --name voxspend --resource-group voxspend-rg --plan voxspend-plan --runtime "DOTNET|10.0"
```

### 2. Configure Environment Variables

```bash
az webapp config appsettings set --name voxspend --resource-group voxspend-rg --settings \
  "DATABASE_URL=Host=<your-db-host>;Port=5432;Database=postgres;Username=postgres;Password=<your-db-password>;SSL Mode=Require;Trust Server Certificate=true" \
  "JWT_SECRET=<your-256-bit-jwt-secret>" \
  "OPENROUTER_API_KEY=<your-openrouter-api-key>" \
  "DEEPGRAM_API_KEY=<your-deepgram-api-key>" \
  "GOOGLE_CLIENT_ID=<your-google-client-id>" \
  "GOOGLE_CLIENT_SECRET=<your-google-client-secret>" \
  "MICROSOFT_CLIENT_ID=<your-microsoft-client-id>" \
  "MICROSOFT_CLIENT_SECRET=<your-microsoft-client-secret>" \
  "OAuth__AllowedRedirectHosts__0=<your-frontend-domain>" \
  "FRONTEND_URL=https://<your-frontend-domain>" \
  "ASPNETCORE_ENVIRONMENT=Production"
```

### 3. Setup GitHub Deployment

1. **Get Azure Credentials**:
   ```bash
   az ad sp create-for-rbac --name "voxspend-github" --role contributor --scopes /subscriptions/{subscription-id}/resourceGroups/voxspend-rg --sdk-auth
   ```

2. **Add GitHub Secret**:
   - Go to GitHub repo → Settings → Secrets and variables → Actions
   - Add secret named `voxspend_SPN`
   - Paste the JSON output from step 1

3. **Push and Deploy**:
   ```bash
   git add .
   git commit -m "feat: add Azure Web App deployment"
   git push origin master
   ```

## 🌐 URLs After Deployment

- **API**: https://voxspend.azurewebsites.net
- **Health Check**: https://voxspend.azurewebsites.net/healthcheck  
- **Swagger**: https://voxspend.azurewebsites.net/swagger

## 🔧 Frontend Configuration

Update your Cloudflare Pages environment variable (Settings → Variables and Secrets, then redeploy):
```
VITE_API_BASE_URL=https://voxspend.azurewebsites.net/api
```

## 💰 Cost Estimate

- **Azure Web App (F1 Free)**: $0/month
- **Supabase**: $0/month (free tier)
- **Cloudflare Pages**: $0/month (free tier)
- **Total**: $0/month ✅

## 🛠️ Troubleshooting

### Check deployment status:
```bash
az webapp log tail --name voxspend --resource-group voxspend-rg
```

### View environment variables:
```bash
az webapp config appsettings list --name voxspend --resource-group voxspend-rg
```

### Restart app:
```bash
az webapp restart --name voxspend --resource-group voxspend-rg
```

## 🎯 Advantages of Web Apps over Container Instances

- ✅ **Simpler**: No Docker needed
- ✅ **Automatic HTTPS**: SSL certificates handled
- ✅ **Better for .NET**: Native runtime support  
- ✅ **Easy scaling**: Scale up/down easily
- ✅ **Monitoring**: Built-in Application Insights
- ✅ **CI/CD**: GitHub integration works perfectly

Your workflow is now ready to deploy automatically on every push to master! 🚀