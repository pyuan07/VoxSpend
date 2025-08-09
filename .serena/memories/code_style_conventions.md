# VoxSpend Code Style and Conventions

## Backend (.NET 8) Conventions

### General C# Style
- **Namespace**: Uses file-scoped namespaces (C# 10+ style)
- **Nullable**: Nullable reference types enabled (`<Nullable>enable</Nullable>`)
- **Implicit Usings**: Enabled (`<ImplicitUsings>enable</ImplicitUsings>`)
- **Target Framework**: net8.0

### Naming Conventions
- **Classes**: PascalCase (e.g., `TransactionsController`, `TransactionService`)
- **Methods**: PascalCase with descriptive names (e.g., `GetTransactions`, `CreateTransaction`)
- **Fields**: camelCase with underscore prefix for private fields (e.g., `_authService`, `_TransactionService`)
- **Properties**: PascalCase
- **Parameters**: camelCase (e.g., `startDate`, `endDate`, `categoryIds`)

### Controller Patterns
- **Base Route**: Defined at controller level with `[Route("api/[controller]")]`
- **HTTP Verbs**: Explicit attributes (`[HttpGet]`, `[HttpPost]`, `[HttpPut]`, `[HttpDelete]`)
- **Parameter Binding**: `[FromQuery]` for query parameters, `[FromBody]` for request bodies
- **Response Wrapping**: Consistent use of `ApiResponse<T>` wrapper class
- **Error Handling**: Try-catch blocks with descriptive error messages
- **Authentication**: Claims-based with `User.FindFirstValue(ClaimTypes.NameIdentifier)`

### Service Layer Patterns
- **Dependency Injection**: Constructor injection with interface-based contracts
- **Async Methods**: All service methods are async with proper `Task<T>` return types
- **Repository Pattern**: Generic repository with specific implementations
- **Specification Pattern**: Used for building complex queries (e.g., `TransactionFilterSpecification`)

### Entity Framework Conventions
- **DbContext**: Centralized in `AppDbContext.cs`
- **Configurations**: Separate configuration classes in `VoxSpend.Data/Configurations`
- **Migrations**: Stored in `VoxSpend.Data/Migrations`
- **Connection Strings**: SQLite with configuration in appsettings.json

## Frontend (React + TypeScript) Conventions

### File Organization
- **Components**: Organized by feature in `src/components`
- **Pages**: Organized by route in `src/pages`
- **Stores**: Zustand stores in `src/stores`
- **Services**: API clients in `src/services`
- **Types**: TypeScript interfaces in `src/types`

### React Component Conventions
- **Function Components**: Prefer function components over class components
- **Default Exports**: Used for page components and main components
- **Named Exports**: Used for utility components and hooks
- **Props Interface**: TypeScript interfaces for component props
- **File Extensions**: `.tsx` for React components, `.ts` for utilities

### Import Conventions
- **Path Alias**: `@/` alias points to `src/` directory
- **External Libraries**: Imported first, then internal modules
- **Destructuring**: Used for React imports (e.g., `import { useState } from 'react'`)

### State Management (Zustand)
- **Store Structure**: Separate stores for different domains (auth, transactions, etc.)
- **Actions**: Defined within store objects
- **Type Safety**: Full TypeScript typing for stores

### Styling
- **Tailwind CSS**: Utility-first CSS framework
- **Component Library**: Radix UI for base components
- **Custom Components**: Extended in `src/components/ui`

### Code Quality
- **ESLint**: Configured with TypeScript and React-specific rules
- **TypeScript**: Strict mode enabled
- **Unused Variables**: Allow underscore prefix for unused parameters

## Development Patterns

### Error Handling
- **Backend**: Consistent API response format with success/error states
- **Frontend**: Try-catch blocks with user-friendly error messages
- **Logging**: NLog for structured logging on backend

### Authentication Flow
- **JWT Tokens**: Access and refresh token pattern
- **Claims-based Authorization**: Using ASP.NET Core claims
- **Google OAuth**: Integrated for social login
- **Token Storage**: Secure handling in frontend stores

### API Design
- **RESTful**: Standard REST conventions for endpoints
- **Pagination**: Built-in pagination support with `PagedResult<T>`
- **Filtering**: Specification pattern for complex filtering
- **CORS**: Configured for localhost:5173 in development