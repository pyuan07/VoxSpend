# VoxSpend Security Configuration Guide

This guide covers how to properly configure VoxSpend for secure deployment in production environments.

## 🔐 Critical Security Settings

### 1. JWT Secret Key Generation

**NEVER** use the development JWT secret in production. Generate a cryptographically secure key:

```bash
# Generate a secure 256-bit JWT secret
openssl rand -base64 32

# Alternative using Node.js
node -e "console.log(require('crypto').randomBytes(32).toString('base64'))"

# Alternative using PowerShell
[Convert]::ToBase64String((1..32 | ForEach {Get-Random -Maximum 256}))
```

### 2. Database Connection Security

**Production Database Configuration:**
- Use connection pooling with limited connections
- Enable SSL/TLS encryption
- Use strong passwords with special characters
- Rotate database credentials regularly
- Use managed database services when possible

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=your-db-host;Port=5432;Database=voxspend;Username=voxspend_user;Password=your-secure-password;SSL Mode=Require;Trust Server Certificate=false;"
  }
}
```

### 3. OAuth Configuration Security

**Secure OAuth Setup:**
```json
{
  "OAuth": {
    "AllowedRedirectHosts": [
      "your-production-domain.com",
      "your-staging-domain.com"
    ]
  }
}
```

**OAuth Best Practices:**
- Whitelist only trusted redirect domains
- Use HTTPS-only redirect URIs in production
- Regularly rotate OAuth client secrets
- Monitor OAuth usage in logs

## 🌐 Environment-Specific Configuration

### Development Environment

For local development, .NET does **not** automatically load `.env` / `.env.local` files when running `dotnet run`. Store development secrets using **.NET User Secrets** (outside the repository):

```bash
dotnet user-secrets --project VoxSpend.WebApi set "JwtSettings:Secret" "dev-jwt-secret-at-least-32-bytes-long"
dotnet user-secrets --project VoxSpend.WebApi set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5434;Database=voxspend;Username=voxspend;Password=your-dev-password;Pooling=true;"
dotnet user-secrets --project VoxSpend.WebApi set "Authentication:Google:ClientId" "your-dev-google-client-id"
dotnet user-secrets --project VoxSpend.WebApi set "Authentication:Google:ClientSecret" "your-dev-google-client-secret"
dotnet user-secrets --project VoxSpend.WebApi set "Authentication:Microsoft:ClientId" "your-dev-microsoft-client-id"
dotnet user-secrets --project VoxSpend.WebApi set "Authentication:Microsoft:ClientSecret" "your-dev-microsoft-client-secret"
```

### Production Environment

For production, use environment variables or secure secret management:

#### Option 1: Environment Variables (Azure App Service, Docker)
```bash
export JWT_SECRET="your-secure-production-jwt-secret"
export DATABASE_URL="your-production-database-connection"
# ... other production secrets
```

#### Option 2: Azure Key Vault Integration
```csharp
// Add to Program.cs for Azure Key Vault integration
builder.Configuration.AddAzureKeyVault(
    new Uri("https://your-keyvault.vault.azure.net/"),
    new DefaultAzureCredential());
```

#### Option 3: AWS Secrets Manager
```csharp
// Add AWS Secrets Manager integration
builder.Configuration.AddSecretsManager(region: RegionEndpoint.USEast1);
```

## 🛡️ Security Headers and Middleware

### Required Security Headers

Add these security headers in `Program.cs`:

```csharp
app.Use(async (context, next) =>
{
    // Security headers
    context.Response.Headers.Add("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Add("X-Frame-Options", "DENY");
    context.Response.Headers.Add("X-XSS-Protection", "1; mode=block");
    context.Response.Headers.Add("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.Add("Content-Security-Policy", 
        "default-src 'self'; script-src 'self' 'unsafe-inline'; style-src 'self' 'unsafe-inline'; img-src 'self' data: https:;");
    
    await next();
});
```

### HTTPS Enforcement

```csharp
// Force HTTPS in production
if (app.Environment.IsProduction())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
```

## 📝 Rate Limiting Configuration

### Production Rate Limits (Recommended)

```json
{
  "RateLimiting": {
    "Auth": {
      "PermitLimit": 3,
      "WindowMinutes": 15,
      "SegmentsPerWindow": 3
    },
    "Register": {
      "PermitLimit": 2,
      "WindowHours": 2
    },
    "PasswordReset": {
      "PermitLimit": 2,
      "WindowMinutes": 30
    },
    "Api": {
      "TokenLimit": 30,
      "TokensPerPeriod": 15,
      "ReplenishmentPeriodMinutes": 1,
      "QueueLimit": 3
    },
    "Global": {
      "PermitLimit": 150,
      "WindowMinutes": 1,
      "GeneralApiLimit": 75
    }
  }
}
```

## 🔒 Secret Management Best Practices

### 1. Secret Rotation Schedule
- **JWT Secrets**: Rotate every 90 days
- **Database Passwords**: Rotate every 30 days
- **API Keys**: Rotate every 60 days
- **OAuth Secrets**: Rotate every 180 days

### 2. Secret Validation
Add startup validation for critical secrets:

```csharp
// Add to Program.cs
public static void ValidateSecrets(IConfiguration configuration)
{
    var jwtSecret = configuration["JwtSettings:Secret"];
    if (string.IsNullOrEmpty(jwtSecret) || jwtSecret.Contains("PLACEHOLDER") || jwtSecret.Length < 32)
    {
        throw new InvalidOperationException("JWT Secret must be configured with a secure key (minimum 32 characters)");
    }

    var dbConnection = configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrEmpty(dbConnection))
    {
        throw new InvalidOperationException("Database connection string must be configured");
    }

    // Validate other critical secrets...
}
```

### 3. Monitoring and Alerting

Set up monitoring for:
- Failed authentication attempts
- Rate limit violations
- Invalid OAuth redirect attempts
- Database connection failures
- API key usage anomalies

## 🚀 Deployment Security Checklist

### Pre-Deployment
- [ ] All secrets moved to environment variables or secret management service
- [ ] JWT secret is cryptographically secure (256-bit minimum)
- [ ] Database uses SSL/TLS encryption
- [ ] OAuth redirect URIs are whitelisted to trusted domains only
- [ ] Rate limiting is configured appropriately for production load
- [ ] Security headers are configured
- [ ] HTTPS is enforced
- [ ] Logging is configured to exclude sensitive data

### Post-Deployment
- [ ] Test OAuth flows with production domains
- [ ] Verify JWT token expiration and refresh works correctly
- [ ] Confirm rate limiting is working as expected
- [ ] Test email verification token validation
- [ ] Monitor logs for any security warnings
- [ ] Verify database performance under load
- [ ] Test backup and recovery procedures

## 🔍 Security Monitoring

### Log Analysis
Monitor these security events:
```csharp
// Critical events to monitor
_logger.LogWarning("Failed authentication attempt for email: {Email}", email);
_logger.LogWarning("Rate limit exceeded for IP: {ClientIP}", clientIP);
_logger.LogWarning("Invalid OAuth redirect attempted: {RedirectUri}", redirectUri);
_logger.LogError("Database connection failed: {ConnectionString}", maskedConnectionString);
```

### Alerting Thresholds
- More than 5 failed authentication attempts from single IP in 15 minutes
- More than 10 rate limit violations in 1 hour
- Any invalid OAuth redirect attempts
- Database connection failure rate > 1%
- JWT validation failure rate > 0.1%

## 🆘 Security Incident Response

### Immediate Actions for Security Incidents
1. **Compromised JWT Secret**: Rotate immediately, invalidate all tokens
2. **Database Breach**: Change all database credentials, audit access logs
3. **API Key Compromise**: Rotate affected API keys, review usage logs
4. **OAuth Issues**: Update redirect URI whitelist, review OAuth logs

### Emergency Contacts
Maintain an updated list of:
- Security team contacts
- Database administrator contacts
- Cloud provider support contacts
- Third-party service provider contacts

---

**Remember**: Security is an ongoing process, not a one-time setup. Regularly review and update your security configuration as your application evolves.