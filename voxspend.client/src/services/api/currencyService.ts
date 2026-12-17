import apiClient from './apiClient';

export interface ExchangeRateResponse {
  fromCurrency: string;
  toCurrency: string;
  rate?: number;
  isAvailable: boolean;
  lastUpdated: string | null;
  source: string;
  age: string; // Will be converted from TimeSpan
}

export interface ExchangeRateUpdateResult {
  updated: boolean;
  message: string;
  ratesCount: number;
  lastUpdate: string;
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
    } catch (error: unknown) {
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
    } catch (error: unknown) {
      console.error('Error updating exchange rates:', error);
      throw error;
    }
  }

  /**
   * Clear exchange rate cache
   * Called after successful rate updates
   */
  clearCache(): void {
    this.rateCache.clear();
  }
}

const currencyService = new CurrencyService();
export default currencyService;