import apiClient from './apiClient';
import { asApiError } from "@/lib/utils";

export interface ExchangeRateResponse {
  fromCurrency: string;
  toCurrency: string;
  rate?: number;
  isAvailable: boolean;
  lastUpdated: string;
  source: string;
  age: string; // Will be converted from TimeSpan
}

export interface ExchangeRateUpdateResult {
  updated: boolean;
  message: string;
  ratesCount: number;
  lastUpdate: string;
}

export interface SupportedCurrenciesResponse {
  currencies: string[];
  lastUpdated: string;
  totalCount: number;
}

/**
 * Service for currency and exchange rate operations
 * Provides clean separation from transfer logic
 */
class CurrencyService {
  private rateCache = new Map<string, { data: ExchangeRateResponse; timestamp: number }>();
  private readonly CACHE_DURATION = 5 * 60 * 1000; // 5 minutes cache

  /**
   * Get exchange rate between two currencies
   * Implements caching for better performance
   */
  async getExchangeRate(fromCurrency: string, toCurrency: string): Promise<ExchangeRateResponse> {
    const cacheKey = `${fromCurrency}-${toCurrency}`;
    
    // Check cache first
    const cached = this.rateCache.get(cacheKey);
    if (cached && Date.now() - cached.timestamp < this.CACHE_DURATION) {
      return cached.data;
    }

    try {
      const response = await apiClient.get<ExchangeRateResponse>(
        `/currency/rate/${fromCurrency}/${toCurrency}`
      );
      
      // The API client already unwraps the response, so response.data is the ExchangeRateResponse directly
      const result = response.data;
      
      // Cache the result
      this.rateCache.set(cacheKey, {
        data: result,
        timestamp: Date.now()
      });

      return result;
    } catch (caught) {
      const error = asApiError(caught);
      console.error(`Error getting exchange rate from ${fromCurrency} to ${toCurrency}:`, error);
      throw error;
    }
  }

  /**
   * Manually trigger exchange rate update
   * Use sparingly due to API rate limits
   */
  async updateExchangeRates(): Promise<ExchangeRateUpdateResult> {
    try {
      const response = await apiClient.post<ExchangeRateUpdateResult>('/currency/update-rates');
      
      // The API client already unwraps the response, so response.data is the ExchangeRateUpdateResult directly
      // Clear cache after successful update
      this.clearCache();

      return response.data;
    } catch (caught) {
      const error = asApiError(caught);
      console.error('Error updating exchange rates:', error);
      throw error;
    }
  }

  /**
   * Get list of supported currencies
   */
  async getSupportedCurrencies(): Promise<SupportedCurrenciesResponse> {
    try {
      const response = await apiClient.get<SupportedCurrenciesResponse>('/currency/supported');
      
      // The API client already unwraps the response, so response.data is the SupportedCurrenciesResponse directly
      return response.data;
    } catch (caught) {
      const error = asApiError(caught);
      console.error('Error getting supported currencies:', error);
      throw error;
    }
  }

  /**
   * Calculate converted amount locally (no API call)
   * Used for real-time calculations in the UI
   */
  calculateConversion(amount: number, exchangeRate: number): number {
    return Math.round(amount * exchangeRate * 100) / 100; // Round to 2 decimal places
  }

  /**
   * Format exchange rate age for display
   */
  formatRateAge(lastUpdated: string): string {
    const now = new Date();
    const updated = new Date(lastUpdated);
    const diffMs = now.getTime() - updated.getTime();
    const diffHours = Math.floor(diffMs / (1000 * 60 * 60));
    
    if (diffHours === 0) {
      const diffMinutes = Math.floor(diffMs / (1000 * 60));
      return `${diffMinutes} minute${diffMinutes !== 1 ? 's' : ''} ago`;
    } else if (diffHours < 24) {
      return `${diffHours} hour${diffHours !== 1 ? 's' : ''} ago`;
    } else {
      const diffDays = Math.floor(diffHours / 24);
      return `${diffDays} day${diffDays !== 1 ? 's' : ''} ago`;
    }
  }

  /**
   * Check if exchange rate is stale and needs refresh
   */
  isRateStale(lastUpdated: string, maxAgeHours: number = 24): boolean {
    const now = new Date();
    const updated = new Date(lastUpdated);
    const diffMs = now.getTime() - updated.getTime();
    const diffHours = diffMs / (1000 * 60 * 60);
    
    return diffHours > maxAgeHours;
  }

  /**
   * Clear exchange rate cache
   * Called after successful rate updates
   */
  clearCache(): void {
    this.rateCache.clear();
  }

  /**
   * Get cache status for debugging
   */
  getCacheStatus(): { size: number; keys: string[] } {
    return {
      size: this.rateCache.size,
      keys: Array.from(this.rateCache.keys())
    };
  }
}

const currencyService = new CurrencyService();
export default currencyService;