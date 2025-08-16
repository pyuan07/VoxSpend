# Transaction Entity Cleanup Plan

## Fields to Remove (Safe to Delete)

### 1. Receipt Processing Fields (Unused)
- `ReceiptImageUrl` - Never used in business logic
- `ReceiptOcrText` - Never used in business logic

### 2. Parent-Child Relationship Fields (Unused)
- `ParentTransactionId` - Has DB structure but not used
- `ParentTransaction` - Navigation property, not used
- `ChildTransactions` - Navigation property, not used

### 3. Tax Field (Unused)
- `TaxAmount` - Defined but never used

### 4. Voice Processing Field (Partially unused)
- `ProcessingErrors` - Defined but not used

## Impact Analysis

### Database Migration Required
A new migration will be needed to remove these columns:
```sql
ALTER TABLE Transactions DROP COLUMN ReceiptImageUrl;
ALTER TABLE Transactions DROP COLUMN ReceiptOcrText;
ALTER TABLE Transactions DROP COLUMN ParentTransactionId;
ALTER TABLE Transactions DROP COLUMN TaxAmount;
ALTER TABLE Transactions DROP COLUMN ProcessingErrors;
```

### Files to Update
1. `VoxSpend.Data/Entities/Transaction.cs` - Remove unused properties
2. `VoxSpend.Core/Dtos/TransactionDto.cs` - Remove corresponding DTO properties
3. `VoxSpend.Data/Configurations/TransactionConfiguration.cs` - Remove property configurations
4. Generate new migration with `dotnet ef migrations add RemoveUnusedTransactionFields`

### Benefits
- **Reduced database size** - Remove 5 unused columns
- **Cleaner codebase** - Remove unnecessary properties from DTOs
- **Better maintainability** - Less confusion about which fields are actually used
- **Performance** - Slightly faster queries due to fewer columns

## Implementation Steps

1. Create a backup of the database
2. Remove unused properties from Transaction entity
3. Remove corresponding properties from all DTOs
4. Update TransactionConfiguration to remove property mappings
5. Generate and apply migration
6. Test thoroughly to ensure no functionality is broken

## Risk Assessment
- **Low Risk**: These fields are confirmed unused in business logic
- **Safe to remove**: No references found in services, controllers, or frontend
- **Reversible**: Can be added back if needed (though data would be lost)