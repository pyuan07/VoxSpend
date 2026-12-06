# VoxSpend - Voice-Based Expense Tracker

A modern expense tracking application that allows users to record transactions via voice input, powered by AI for automatic categorization and data extraction.

## 🏗️ Architecture

- **Backend**: .NET 10 Web API with PostgreSQL
- **Frontend**: React + TypeScript with Vite
- **Voice Processing**: Vosk (offline) + Deepgram (cloud) 
- **AI Services**: OpenRouter, OpenAI, Anthropic, Gemini (pick with `AI_DEFAULT_PROVIDER`)
- **Natural Language Processing**: Advanced date parsing with 20+ patterns
- **Authentication**: JWT with Google & Microsoft OAuth

## 🚀 Quick Start

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Node.js 18+](https://nodejs.org/)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- [Git](https://git-scm.com/)

### 1. Clone the Repository

```bash
git clone <repository-url>
cd VoxSpend
```

### 2. Start PostgreSQL Database

The `db` service in `docker-compose.yml` matches the development connection string (`localhost:5434`, database and user `voxspend`).

```bash
# Copy the template and set POSTGRES_PASSWORD (keep POSTGRES_DB/POSTGRES_USER as voxspend)
cp .env.template .env

# Start only the database
docker compose up -d db

# Give the API the same password (the dev connection string has none)
cd VoxSpend.WebApi
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5434;Database=voxspend;Username=voxspend;Password=<POSTGRES_PASSWORD>;Pooling=true;"
cd ..
```

### 3. Backend Setup

```bash
# Navigate to API project
cd VoxSpend.WebApi

# Restore NuGet packages
dotnet restore

# Run database migrations
dotnet ef database update -p ../VoxSpend.Data -s .

# Start the API server
dotnet run
```

The API will be available at: `http://localhost:5298`

### 4. Frontend Setup

```bash
# Navigate to client project
cd voxspend.client

# Install dependencies
npm install

# Start development server
npm run dev
```

The frontend will be available at: `https://localhost:5173`

## 🔧 Configuration

### Backend Configuration

Non-secret defaults live in `VoxSpend.WebApi/appsettings.json` and `VoxSpend.WebApi/appsettings.Development.json`. For local development secrets (recommended — avoids committing keys and `dotnet run` does not auto-load `.env` files), use **.NET User Secrets**:

```bash
dotnet user-secrets --project VoxSpend.WebApi set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5434;Database=voxspend;Username=voxspend;Password=your-db-password;Pooling=true;"
dotnet user-secrets --project VoxSpend.WebApi set "JwtSettings:Secret" "your-super-secure-256-bit-jwt-secret"
dotnet user-secrets --project VoxSpend.WebApi set "AiSettings:OpenRouter:ApiKey" "your-openrouter-api-key"
dotnet user-secrets --project VoxSpend.WebApi set "DeepgramSettings:ApiKey" "your-deepgram-api-key"
dotnet user-secrets --project VoxSpend.WebApi set "Authentication:Google:ClientId" "your-google-client-id"
dotnet user-secrets --project VoxSpend.WebApi set "Authentication:Google:ClientSecret" "your-google-client-secret"
dotnet user-secrets --project VoxSpend.WebApi set "Authentication:Microsoft:ClientId" "your-microsoft-client-id"
dotnet user-secrets --project VoxSpend.WebApi set "Authentication:Microsoft:ClientSecret" "your-microsoft-client-secret"
```

If you prefer overriding via `appsettings.Development.json`, the relevant configuration structure is:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5434;Database=voxspend;Username=voxspend;Password=your-db-password;Pooling=true;"
  },
  "JwtSettings": {
    "Secret": "your-super-secret-jwt-key-at-least-32-bytes",
    "Issuer": "VoxSpend",
    "Audience": "VoxSpendClient"
  },
  "VoiceSettings": {
    "DefaultProvider": "deepgram"
  },
  "Authentication": {
    "Google": {
      "ClientId": "your-google-client-id",
      "ClientSecret": "your-google-client-secret"
    },
    "Microsoft": {
      "ClientId": "your-microsoft-client-id",
      "ClientSecret": "your-microsoft-client-secret"
    }
  },
  "DeepgramSettings": {
    "ApiKey": "your-deepgram-api-key"
  },
  "AiSettings": {
    "DefaultProvider": "openrouter",
    "OpenRouter": {
      "ApiKey": "your-openrouter-api-key",
      "Endpoint": "https://openrouter.ai/api/v1/chat/completions"
    }
  }
}
```

### OAuth Setup (Google & Microsoft)

OAuth token exchange is handled by `VoxSpend.WebApi` (no frontend OAuth env vars are required). Both providers always redirect back to `<frontend-origin>/login`:
- **Local dev**: `https://localhost:5173/login`
- **Production**: `https://<your-frontend-domain>/login`

1. **Google (Google Cloud Console)**: Create a **Web application** OAuth 2.0 Client ID with authorized origin `https://localhost:5173` (and your production origin) and redirect URI `<origin>/login`.
2. **Microsoft (Microsoft Entra ID → App registrations)**: Register an app with supported account types **Accounts in any organizational directory and personal Microsoft accounts**, add a **Web** redirect URI `<origin>/login`, create a client secret, and ensure Microsoft Graph delegated permissions include `User.Read`, `openid`, `profile`, and `email`.
3. **Production custom domains**: Add your frontend hostname to `OAuth:AllowedRedirectHosts` (or env var `OAuth__AllowedRedirectHosts__0`) and set `FRONTEND_URL=https://<your-frontend-domain>`.

### Environment Variables (Optional)

```bash
# Database
ConnectionStrings__DefaultConnection="Host=localhost;Port=5434;Database=voxspend;Username=voxspend;Password=your-db-password;Pooling=true;"

# JWT
JwtSettings__Secret="your-super-secret-jwt-key-at-least-32-bytes"

# AI & Voice Services
AiSettings__OpenRouter__ApiKey="your-openrouter-api-key"
DeepgramSettings__ApiKey="your-deepgram-api-key"
VoiceSettings__DefaultProvider="deepgram"

# OAuth (Google & Microsoft)
Authentication__Google__ClientId="your-google-client-id"
Authentication__Google__ClientSecret="your-google-client-secret"
Authentication__Microsoft__ClientId="your-microsoft-client-id"
Authentication__Microsoft__ClientSecret="your-microsoft-client-secret"
```

## 🗄️ Database Management

### Database Migrations

```bash
# Create new migration
dotnet ef migrations add MigrationName -p VoxSpend.Data -s VoxSpend.WebApi

# Apply migrations
dotnet ef database update -p VoxSpend.Data -s VoxSpend.WebApi

# Remove last migration (if not applied)
dotnet ef migrations remove -p VoxSpend.Data -s VoxSpend.WebApi
```

### Database Schema

The database contains these main tables:

- **Users**: User accounts and authentication
- **Categories**: Transaction categories (Food, Transportation, etc.)
- **Transactions**: Main transaction records with voice processing metadata
- **Budgets**: Budget management and tracking

### Reset Database

```bash
# Reset PostgreSQL database
docker exec voxspend-postgres psql -U voxspend_user -d VoxSpendDb_Dev -c "DROP SCHEMA public CASCADE; CREATE SCHEMA public;"

# Re-run migrations
dotnet ef database update -p VoxSpend.Data -s VoxSpend.WebApi
```

## 🐳 Docker Commands

### PostgreSQL Container Management

```bash
# Start existing container
docker start voxspend-postgres

# Stop container
docker stop voxspend-postgres

# View container logs
docker logs voxspend-postgres

# Access PostgreSQL shell
docker exec -it voxspend-postgres psql -U voxspend_user -d VoxSpendDb_Dev

# Remove container (data will be lost)
docker rm -f voxspend-postgres
```

### Useful PostgreSQL Commands

```sql
-- List all tables
\dt

-- Describe table structure
\d table_name

-- View table data
SELECT * FROM "Users" LIMIT 10;
SELECT * FROM "Categories";
SELECT * FROM "Transactions" LIMIT 5;

-- Exit PostgreSQL shell
\q
```

## 🔨 Development Commands

### Backend (.NET)

```bash
# Build solution
dotnet build

# Run specific project
dotnet run --project VoxSpend.WebApi

# Watch for changes (hot reload)
dotnet watch run --project VoxSpend.WebApi

# Run tests
dotnet test

# Clean build artifacts
dotnet clean
```

### Frontend (React)

```bash
# Install dependencies
npm install

# Start development server
npm run dev

# Build for production
npm run build

# Preview production build
npm run preview

# Lint code
npm run lint

# Type check
npm run type-check
```

## 🧪 Testing the Application

### 1. API Health Check

Visit: `http://localhost:5298/healthcheck` or `http://localhost:5298/swagger`

### 2. Test Voice Processing

```bash
# Example: Upload audio file for transaction extraction
curl -X POST "http://localhost:5298/api/voice/voice-to-transaction" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -F "audioFile=@path/to/audio.wav"
```

### 3. Test Voice-to-Transaction Processing

```bash
# Test natural language date processing via voice
curl -X POST "http://localhost:5298/api/voice/voice-to-transaction" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -F "audioFile=@path/to/audio.wav"

# Example voice inputs that work:
# "Yesterday I spent twelve dollars on coffee"
# "Last Friday I had lunch for fifteen dollars" 
# "Two days ago I bought groceries for forty-five dollars"
# "On March 15th I paid rent twelve hundred dollars"
```

### 4. Test Transaction Creation

```bash
# Create a transaction
curl -X POST "http://localhost:5298/api/transactions" \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_JWT_TOKEN" \
  -d '{
    "description": "Lunch at McDonalds",
    "amount": 12.50,
    "currency": "USD",
    "type": 0,
    "categoryId": 1,
    "merchantName": "McDonalds"
  }'
```

## 🔍 Troubleshooting

### Common Issues

**1. Database Connection Failed**
```bash
# Check if PostgreSQL container is running
docker ps

# Check connection string in appsettings.json
# Ensure PostgreSQL is accessible on localhost:5432
```

**2. Migration Errors**
```bash
# Reset database and re-run migrations
docker exec voxspend-postgres psql -U voxspend_user -d VoxSpendDb_Dev -c "DROP SCHEMA public CASCADE; CREATE SCHEMA public;"
dotnet ef database update -p VoxSpend.Data -s VoxSpend.WebApi
```

**3. Docker Issues**
```bash
# Ensure Docker Desktop is running
docker version

# Remove and recreate PostgreSQL container
docker rm -f voxspend-postgres
# Then run the docker run command again
```

**4. Frontend CORS Issues**
- Ensure the backend API is running on the expected port
- Check vite.config.ts proxy settings

**5. Build Errors**
```bash
# Clean and restore
dotnet clean
dotnet restore
dotnet build
```

## 📚 API Documentation

Once the application is running, visit:
- **Swagger UI**: `http://localhost:5298/swagger`
- **API Endpoints**: `http://localhost:5298/api/`

### Key Endpoints

- `POST /api/auth/login` - User authentication
- `GET /api/transactions` - Get transactions
- `POST /api/transactions` - Create transaction
- `POST /api/voice/voice-to-transaction` - Voice-to-transaction conversion
- `GET /api/categories` - Get categories
- `POST /api/budgets` - Create budget

## 🧠 Enhanced Natural Language Processing

VoxSpend features industry-standard natural language date processing that understands 20+ date patterns:

### Supported Date Expressions

**Relative Dates**
- "today", "yesterday", "tomorrow"
- "2 days ago", "3 weeks ago", "last month"

**Weekday References** 
- "last Monday", "next Friday", "this Tuesday"
- "Monday" (assumes this week)

**Specific Dates**
- "January 15th", "March 3rd", "on the 25th"
- "2024-03-15", "03/15/2024", "March 15, 2024"

**Intelligent Time Assignment**
- Breakfast → 8:00 AM
- Lunch → 12:00 PM  
- Dinner → 7:00 PM
- Coffee (morning) → 8:00 AM
- Shopping → 2:00 PM

### Processing Flow
1. **Enhanced AI Prompts** with comprehensive date examples
2. **Date Context Extraction** from original voice text
3. **Natural Language Parsing** using advanced algorithms  
4. **Smart Time Assignment** based on transaction context
5. **Validation & Fallback** for edge cases

### Example Voice Inputs
```
"Yesterday I spent twelve dollars on coffee" 
→ Date: [Yesterday] 8:00 AM, Amount: $12.00, Category: Food & Dining

"Last Friday I had lunch for fifteen dollars"
→ Date: [Last Friday] 12:00 PM, Amount: $15.00, Category: Food & Dining

"Two weeks ago I paid rent twelve hundred dollars"  
→ Date: [14 days ago] 12:00 PM, Amount: $1200.00, Category: Housing
```

## 📖 More Documentation

- [docs/DEPLOYMENT.md](docs/DEPLOYMENT.md) and [docs/AZURE-WEBAPP-SETUP.md](docs/AZURE-WEBAPP-SETUP.md): production hosting
- [docs/SETUP_CHECKLIST.md](docs/SETUP_CHECKLIST.md): every setting needed for a full deployment
- [docs/SECURITY-CONFIGURATION.md](docs/SECURITY-CONFIGURATION.md): secrets and security settings
- [docs/MOBILE_SETUP.md](docs/MOBILE_SETUP.md): Android/iOS app (Capacitor)
- [docs/TESTING.md](docs/TESTING.md): manual and end-to-end testing

## 🤝 Contributing

1. Fork the repository
2. Create a feature branch: `git checkout -b feature/amazing-feature`
3. Commit changes: `git commit -m 'Add amazing feature'`
4. Push to branch: `git push origin feature/amazing-feature`
5. Open a Pull Request

## 📝 License

This project is licensed under the MIT License - see the LICENSE file for details.

---

## 🎯 Next Steps for Production

1. **Environment Variables**: Use proper secret management
2. **SSL/HTTPS**: Configure certificates for production
3. **Monitoring**: Add logging and monitoring (e.g., Serilog, Application Insights)
4. **Docker Compose**: Container orchestration for production deployment
5. **CI/CD**: GitHub Actions for automated testing and deployment
6. **Performance**: Add caching, connection pooling, and optimization


☐ Enhance transaction confirmation UI with better editing capabilities
     ☐ Implement spending analytics and reporting dashboard
     ☐ Add export functionality (CSV/Excel)
     ☐ Implement budget management system
     ☐ Add merchant recognition database
     ☐ Create voice command interface for queries
     ☐ Implement confidence score display and low-confidence handling
     ☐ Add advanced error handling and offline support
     ☐ Implement transaction search and filtering
     ☐ Add spending pattern analysis