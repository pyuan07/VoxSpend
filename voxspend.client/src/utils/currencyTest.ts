/**
 * Simple test to verify currency standardization
 * This file can be deleted after verification
 */

import { 
  CurrencyCode, 
  getCurrencySymbol, 
  getCurrencyName, 
  getCurrencyDecimalPlaces,
  getAllCurrencies,
  getCommonCurrencies,
  isValidCurrencyCode
} from '../types/currency';

// Test currency operations
export function testCurrencyStandardization() {
  console.log('🧪 Testing Currency Standardization...');
  
  // Test 1: Basic currency info
  console.log('📍 Test 1: Basic Currency Info');
  console.log('USD Symbol:', getCurrencySymbol(CurrencyCode.USD));
  console.log('EUR Name:', getCurrencyName(CurrencyCode.EUR));
  console.log('JPY Decimals:', getCurrencyDecimalPlaces(CurrencyCode.JPY));
  
  // Test 2: All currencies count
  const allCurrencies = getAllCurrencies();
  console.log('📍 Test 2: Total currencies:', allCurrencies.length);
  
  // Test 3: Common currencies
  const commonCurrencies = getCommonCurrencies();
  console.log('📍 Test 3: Common currencies:', commonCurrencies.length);
  console.log('Common currencies list:', commonCurrencies.map(c => c).join(', '));
  
  // Test 4: Currency validation
  console.log('📍 Test 4: Currency Validation');
  console.log('USD is valid:', isValidCurrencyCode('USD'));
  console.log('INVALID is valid:', isValidCurrencyCode('INVALID'));
  
  // Test 5: Different decimal places
  console.log('📍 Test 5: Decimal Places');
  console.log('USD decimals:', getCurrencyDecimalPlaces(CurrencyCode.USD)); // Should be 2
  console.log('JPY decimals:', getCurrencyDecimalPlaces(CurrencyCode.JPY)); // Should be 0
  console.log('BHD decimals:', getCurrencyDecimalPlaces(CurrencyCode.BHD)); // Should be 3
  
  // Test 6: Backend compatibility check
  console.log('📍 Test 6: Backend Compatibility');
  // Test a few currencies from the backend enum
  const backendCurrencies = ['AED', 'ZWL', 'FOK', 'XPF'];
  backendCurrencies.forEach(code => {
    const isValid = isValidCurrencyCode(code);
    console.log(`${code}: ${isValid ? '✅ Valid' : '❌ Invalid'}`);
  });
  
  console.log('✅ Currency standardization tests completed!');
}

// Run tests in development
if (process.env.NODE_ENV === 'development') {
  // Uncomment this line to run tests
  // testCurrencyStandardization();
}