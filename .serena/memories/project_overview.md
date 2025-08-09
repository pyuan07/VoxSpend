# VoxSpend Project Overview

## Purpose
VoxSpend is a voice-based expense tracking application that allows users to record transactions via voice input, which are then processed using AI services for categorization and data extraction.

## Tech Stack

### Backend (.NET 8)
- **Framework**: .NET 8 Web API
- **Database**: SQLite with Entity Framework Core
- **Architecture**: Clean Architecture with three main layers:
  - `VoxSpend.Core`: Business logic, services, interfaces, DTOs, and domain models
  - `VoxSpend.Data`: Data access layer with Entity Framework Core, repositories
  - `VoxSpend.WebApi`: REST API controllers, middleware, and application startup

### Frontend (React + TypeScript)
- **Framework**: React 18 with TypeScript
- **Build Tool**: Vite
- **State Management**: Zustand
- **UI Library**: Radix UI components with Tailwind CSS
- **Routing**: React Router DOM
- **HTTP Client**: Axios with interceptors
- **Charts**: Chart.js with React integration

### Key Integrations
- **AI Services**: Multiple providers (OpenRouter, DeepSeek, GitHub) via `IAiService` interface
- **Voice Services**: Vosk (offline) and Deepgram (cloud-based) via `IVoiceService` interface
- **Authentication**: JWT with refresh tokens, Google OAuth integration
- **Logging**: NLog for structured logging
- **Mapping**: AutoMapper for DTO/Entity conversions

## Architecture Patterns
- **Repository Pattern**: Generic repository with specific implementations
- **Service Layer Pattern**: Business logic encapsulated in services with DI
- **Specification Pattern**: For building complex queries and filters
- **Clean Architecture**: Clear separation of concerns across layers
- **Claims-based Authorization**: Using `ClaimTypes.NameIdentifier`

## Database Structure
- SQLite database with Entity Framework Core
- Automatic timestamp handling (CreatedAt/UpdatedAt)
- User context injection via HttpContextAccessor
- Migration-based schema management