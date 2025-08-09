# Task Completion Workflow for VoxSpend

## When a coding task is completed, always run these commands to ensure code quality:

### Backend (.NET) Tasks
After making changes to any C# code:

1. **Build Check**
   ```bash
   dotnet build
   ```
   - Ensures compilation succeeds
   - Catches syntax and type errors
   - Verifies all dependencies are resolved

2. **Database Migrations (if data model changes)**
   ```bash
   dotnet ef migrations add <DescriptiveName> -p VoxSpend.Data -s VoxSpend.WebApi
   dotnet ef database update -p VoxSpend.Data -s VoxSpend.WebApi
   ```

3. **Run Application (optional verification)**
   ```bash
   dotnet run --project VoxSpend.WebApi
   ```

### Frontend (React + TypeScript) Tasks
After making changes to frontend code:

1. **Navigate to Client Directory**
   ```bash
   cd voxspend.client
   ```

2. **Lint Check**
   ```bash
   npm run lint
   ```
   - Catches TypeScript errors
   - Ensures React best practices
   - Verifies code style consistency

3. **Production Build Test**
   ```bash
   npm run build
   ```
   - Verifies the code can be built for production
   - Catches build-time errors
   - Ensures all dependencies are available

4. **Run Development Server (optional verification)**
   ```bash
   npm run dev
   ```

## Important Notes

### No Test Suite Currently
- The project does not currently have unit tests or integration tests set up
- When tests are added in the future, include `dotnet test` for backend and appropriate npm test commands for frontend

### Database Considerations
- Always check if Entity Framework migrations are needed after data model changes
- SQLite database file is included in the repository for development
- Migration files should be committed to version control

### Development Environment
- Backend runs on http://localhost:5298
- Frontend runs on https://localhost:5173
- Frontend automatically proxies API calls to backend during development
- HTTPS certificates are auto-generated via dotnet dev-certs

### Before Committing Code
1. Ensure all build checks pass
2. Verify lint checks pass
3. Test the functionality manually if possible
4. Check that no sensitive information (API keys, secrets) is committed

### API Documentation
- Swagger/OpenAPI documentation available at `/swagger` when backend is running
- API endpoints follow RESTful conventions
- All responses wrapped in `ApiResponse<T>` format