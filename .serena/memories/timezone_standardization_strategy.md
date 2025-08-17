# VoxSpend Timezone Standardization Strategy

## Problem Identified
Users were experiencing timezone issues where transactions created "today" were showing yesterday's date for CreatedDate, and transfer dates were also showing as yesterday. This was caused by inconsistent timezone handling between frontend and backend.

## Root Cause Analysis

### Original Issues:
1. **Frontend Date Conversion**: The `toLocalISOString()` function was converting user dates to midnight UTC (`2025-01-15T00:00:00.000Z`), which could appear as the previous day when converted back to user timezone
2. **Mixed DateTime/DateTimeOffset Usage**: Some APIs used `DateTime` parameters instead of `DateTimeOffset`
3. **Default Values**: CreateTransactionDto had `DateTimeOffset.UtcNow` as default, which could create confusion

### Industry Best Practices Applied:
Based on how financial apps like Mint, YNAB, and banking apps handle this:
- Store transaction dates as user-intended calendar dates
- Separate business dates from audit timestamps  
- Always preserve user timezone context
- Use ISO date strings with explicit timezone info

## Solution Implemented

### 1. Frontend Date Utilities (Primary Fix)
**File**: `voxspend.client/src/lib/dateUtils.ts`

#### Key Changes:
- **parseDate()**: Now properly extracts calendar dates from ISO strings and creates local Date objects
- **toLocalISOString()**: Changed to use noon local time instead of midnight UTC to avoid timezone edge cases
- **formatDisplayDate()**: Uses consistent parseDate() function for all parsing
- **getTodayInUserTimezone()**: New utility for getting today's date in user timezone

#### Strategy:
```typescript
// OLD: Created midnight UTC which could show as yesterday
return `${year}-${month}-${day}T00:00:00.000Z`;

// NEW: Creates noon local time to avoid DST/timezone issues  
const noonLocalTime = new Date(year, month, day, 12, 0, 0);
return noonLocalTime.toISOString();
```

### 2. Transaction Form Updates
**File**: `voxspend.client/src/components/transactions/TransactionModal/TransactionForm.tsx`

- Updated default date to use `getTodayInUserTimezone()` instead of `new Date()`
- Ensures new transactions always start with today's date in user timezone

### 3. Backend DTO Cleanup
**Files**: 
- `VoxSpend.Core/Dtos/TransactionDto.cs`
- `VoxSpend.Core/AiPrompts/AiTransactionPrompts.cs`

- Removed `= DateTimeOffset.UtcNow` default from CreateTransactionDto
- Frontend should always provide the intended date

### 4. Backend Best Practices (Already Good)
The backend was already following good practices:
- Using `DateTimeOffset` for all timestamps
- `AppDbContext.SaveChangesAsync()` sets CreatedAt/UpdatedAt to `DateTimeOffset.UtcNow`
- Transfer service uses `DateTimeOffset.UtcNow` for transfer dates

## Timezone Strategy Summary

### For Transaction Dates (User Business Logic):
- **Frontend**: User selects calendar date → converted to noon local time ISO string
- **Backend**: Stores as DateTimeOffset preserving timezone information  
- **Display**: Extract calendar date components and display in user's locale

### For Audit Timestamps (CreatedAt/UpdatedAt):
- **Backend**: Always use `DateTimeOffset.UtcNow` for consistency
- **Display**: Show in user's local timezone with relative time ("2 hours ago")

### For Transfer Dates:
- **Backend**: Use `DateTimeOffset.UtcNow` to timestamp when transfer occurred
- **Frontend**: Parse and display in user timezone

## Testing Recommendations

### Scenarios to Test:
1. **Create transaction today** → Should show today's date
2. **Create transaction and refresh** → Date should remain the same  
3. **Transfer between accounts** → Transfer date should be current
4. **Users in different timezones** → Each sees dates in their timezone
5. **DST transitions** → Dates should remain consistent

### Edge Cases Handled:
- **DST transitions**: Using noon avoids midnight edge cases
- **Timezone boundaries**: Calendar dates preserved regardless of timezone
- **Invalid dates**: Graceful fallbacks to current date

## Implementation Status
✅ Frontend date utilities updated
✅ Transaction form using new utilities  
✅ Backend DTOs cleaned up
✅ TypeScript compilation fixes
⏳ Testing in different timezones needed
⏳ User acceptance testing needed

## Future Considerations
- Consider adding user timezone preference to profile
- Implement server-side timezone validation
- Add timezone info to transaction export features
- Consider displaying timezone info in transaction details for clarity