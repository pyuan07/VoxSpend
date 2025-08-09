# VoxSpend Key File Locations

## Backend Structure

### Core Business Logic (`VoxSpend.Core/`)
- **Services**: `VoxSpend.Core/Services/` - Business logic implementations
- **Interfaces**: `VoxSpend.Core/Interfaces/` - Service contracts and abstractions
- **DTOs**: `VoxSpend.Core/Dtos/` - Data transfer objects
- **Models**: `VoxSpend.Core/Models/` - Domain models
- **AI Prompts**: `VoxSpend.Core/AiPrompts/AiTransactionPrompts.cs` - System prompts for AI services
- **Mapping**: `VoxSpend.Core/Mapping/` - AutoMapper profiles
- **Specifications**: `VoxSpend.Core/Specifications/` - Query specification classes

### Data Access Layer (`VoxSpend.Data/`)
- **Database Context**: `VoxSpend.Data/AppDbContext.cs` - Entity Framework DbContext
- **Entities**: `VoxSpend.Data/Entities/` - Database entity models
- **Repositories**: `VoxSpend.Data/Repositories/` - Repository implementations
- **Configurations**: `VoxSpend.Data/Configurations/` - Entity configuration classes
- **Migrations**: `VoxSpend.Data/Migrations/` - EF Core migration files

### Web API Layer (`VoxSpend.WebApi/`)
- **Startup Configuration**: `VoxSpend.WebApi/Program.cs` - Application startup and DI container
- **Controllers**: `VoxSpend.WebApi/Controllers/` - API endpoints
  - `TransactionsController.cs` - Transaction CRUD operations
  - `AuthController.cs` - Authentication endpoints
  - `VoiceController.cs` - Voice processing endpoints
  - `CategoriesController.cs` - Category management
  - `UserController.cs` - User management
- **Middleware**: `VoxSpend.WebApi/Middleware/` - Custom middleware components
- **Configuration**: 
  - `appsettings.json` - Production configuration
  - `appsettings.Development.json` - Development settings
- **Database**: `VoxSpendDb.sqlite` - SQLite database file
- **Voice Models**: `VoxSpend.WebApi/VoskModels/` - Vosk speech recognition models

## Frontend Structure (`voxspend.client/`)

### Application Entry Points
- **Main Entry**: `src/main.tsx` - Application bootstrap
- **App Component**: `src/App.tsx` - Main routing configuration

### Components
- **UI Components**: `src/components/ui/` - Reusable UI components (Radix UI based)
- **Feature Components**: `src/components/` - Feature-specific components
- **Transaction Modal**: `src/components/transactions/TransactionModal/` - Voice recording interface
- **Voice Recorder**: `src/components/transactions/TransactionModal/VoiceRecorder.tsx` - Voice input component

### Pages
- **Authentication**: `src/pages/Auth/` - Login, register, password reset pages
- **Dashboard**: `src/pages/Dashboard/DashboardPage.tsx` - Main dashboard
- **Transactions**: `src/pages/Transactions/TransactionListPage.tsx` - Transaction management
- **Profile**: `src/pages/Profile/ProfilePage.tsx` - User profile management

### State Management
- **Stores**: `src/stores/` - Zustand state stores
- **Types**: `src/types/` - TypeScript type definitions
- **Services**: `src/services/` - API client services

### Configuration Files
- **Build Configuration**: `vite.config.ts` - Vite build configuration with backend proxy
- **TypeScript**: `tsconfig.json`, `tsconfig.app.json`, `tsconfig.node.json`
- **Styling**: `tailwind.config.js`, `postcss.config.js`
- **Linting**: `eslint.config.js`
- **Package Management**: `package.json` - Dependencies and scripts

## Solution-Level Files
- **Solution File**: `VoxSpend.sln` - Visual Studio solution configuration
- **Documentation**: `CLAUDE.md` - Claude Code project instructions
- **Git Configuration**: `.gitignore`, `.gitattributes`
- **License**: `LICENSE.txt`

## Development Configuration
- **VSCode Settings**: `.vscode/` - Editor configuration
- **Claude Configuration**: `.claude/` - Claude Code specific settings
- **Serena Configuration**: `.serena/` - MCP Serena project settings

## Important Directories to Know
- Voice models are stored in `VoxSpend.WebApi/VoskModels/`
- Database migrations are in `VoxSpend.Data/Migrations/`
- React component library is in `voxspend.client/src/components/ui/`
- API documentation is available via Swagger at `/swagger` endpoint when running