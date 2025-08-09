# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

VoxSpend is a voice-based expense tracking application with a .NET 8 Web API backend and React frontend. The application enables users to record transactions via voice input, which are then processed using AI services for categorization and data extraction.

## Architecture

### Backend (.NET 8)
- **VoxSpend.Core**: Business logic layer containing services, interfaces, DTOs, and domain models
- **VoxSpend.Data**: Data access layer with Entity Framework Core, repositories, and SQLite database
- **VoxSpend.WebApi**: REST API controllers, middleware, and application startup configuration

### Frontend (React + TypeScript)
- Built with Vite, React 18, and TypeScript
- Uses Zustand for state management
- UI components built with Radix UI and Tailwind CSS
- Routing handled by React Router DOM

### Key Integrations
- **AI Services**: Multiple AI providers supported (OpenRouter, DeepSeek, GitHub) for transaction processing
- **Voice Services**: Speech-to-text via Vosk (offline) and Deepgram (cloud-based)
- **Authentication**: JWT-based auth with Google OAuth integration
- **Database**: SQLite with Entity Framework Core migrations

## Development Commands

### Backend (.NET)
```bash
# Build the solution
dotnet build

# Run the Web API (from VoxSpend.WebApi directory)
dotnet run

# Create new migration
dotnet ef migrations add <MigrationName> -p VoxSpend.Data -s VoxSpend.WebApi

# Update database
dotnet ef database update -p VoxSpend.Data -s VoxSpend.WebApi

# Run specific project
dotnet run --project VoxSpend.WebApi
```

### Frontend (React)
```bash
# Navigate to client directory first
cd voxspend.client

# Install dependencies
npm install

# Start development server
npm run dev

# Build for production
npm run build

# Lint code
npm run lint

# Preview production build
npm run preview
```

## Key Patterns and Conventions

### Backend Architecture
- **Repository Pattern**: Generic repository with specific repositories for entities
- **Service Layer**: Business logic encapsulated in services with dependency injection
- **AutoMapper**: Used for DTO/Entity mapping with specific mapping profiles
- **Clean Architecture**: Clear separation of concerns across Core, Data, and WebApi layers

### Authentication Flow
- JWT tokens with refresh token support
- Claims-based authorization using `ClaimTypes.NameIdentifier`
- Google OAuth integration for social login
- Automatic Bearer token handling in middleware

### AI Service Integration
- Pluggable AI service providers via `IAiService` interface
- Generic methods for processing single objects or collections
- Configurable temperature and token limits
- System prompts stored in `AiPrompts/AiTransactionPrompts.cs`

### Voice Processing
- Multiple voice service providers via `IVoiceService` interface
- Configurable default provider in appsettings.json
- Language-specific voice recognition support
- Stream-based audio processing

### Frontend State Management
- Zustand stores for auth, transactions, categories, users, and voice
- Persistent auth state with automatic token management
- Type-safe API client with axios interceptors

### Database Context
- Automatic timestamp handling for CreatedAt/UpdatedAt fields
- User context injection via HttpContextAccessor
- Entity configurations in separate configuration classes

## Configuration

### Backend Settings (appsettings.json)
- `ConnectionStrings:DefaultConnection`: SQLite database path
- `JwtSettings`: Token configuration (Issuer, Audience, Secret)
- `VoiceSettings:DefaultProvider`: Default voice service ("vosk" or "deepgram")
- Various API keys for external services

### Frontend Environment
- Vite configuration in `vite.config.ts`
- Backend proxy setup for development
- HTTPS development certificate handling

## Important File Locations

- **Database Context**: `VoxSpend.Data/AppDbContext.cs`
- **API Startup**: `VoxSpend.WebApi/Program.cs`
- **React App Entry**: `voxspend.client/src/App.tsx`
- **Voice Recording**: `voxspend.client/src/components/transactions/TransactionModal/VoiceRecorder.tsx`
- **AI Processing**: `VoxSpend.Core/Services/TransactionProcessingService.cs`
- **Migration Files**: `VoxSpend.Data/Migrations/`

## Development Notes

- The application uses CORS policy "AllowVoxSpendClient" for localhost:5173
- NLog is configured for structured logging
- Entity Framework migrations should be run from the WebApi project
- The frontend includes automatic backend health checking in development mode
- Voice models (Vosk) are stored in `VoxSpend.WebApi/VoskModels/`