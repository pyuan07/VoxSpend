# VoxSpend Development Commands

## Windows System Commands
- `dir` - List files and directories
- `cd` - Change directory
- `type` - Read file contents (equivalent to `cat` on Unix)
- `findstr` - Search text in files (equivalent to `grep` on Unix)
- `git` - Git version control operations

## Backend Commands (.NET 8)
Navigate to the root directory (where VoxSpend.sln is located):

### Build and Run
```bash
# Build the entire solution
dotnet build

# Run the Web API (from VoxSpend.WebApi directory)
cd VoxSpend.WebApi
dotnet run

# Or run from solution root
dotnet run --project VoxSpend.WebApi
```

### Database Management
```bash
# Create new migration (from solution root)
dotnet ef migrations add <MigrationName> -p VoxSpend.Data -s VoxSpend.WebApi

# Update database to latest migration
dotnet ef database update -p VoxSpend.Data -s VoxSpend.WebApi

# List migrations
dotnet ef migrations list -p VoxSpend.Data -s VoxSpend.WebApi
```

### Testing
```bash
# Run all tests (no test projects currently exist)
dotnet test
```

## Frontend Commands (React + TypeScript)
Navigate to the client directory first:
```bash
cd voxspend.client
```

### Development
```bash
# Install dependencies
npm install

# Start development server (with hot reload)
npm run dev

# Build for production
npm run build

# Preview production build
npm run preview
```

### Code Quality
```bash
# Lint TypeScript/React code
npm run lint

# No formatter command found (ESLint only)
```

## Development Workflow
1. Start backend: `dotnet run --project VoxSpend.WebApi`
2. Start frontend: `cd voxspend.client && npm run dev`
3. Backend runs on http://localhost:5298
4. Frontend runs on https://localhost:5173
5. Frontend proxies API calls to backend automatically

## Task Completion Commands
When completing coding tasks, run these commands to ensure code quality:

### Backend
```bash
dotnet build  # Ensure compilation succeeds
```

### Frontend
```bash
cd voxspend.client
npm run lint  # Check for linting issues
npm run build  # Ensure production build works
```