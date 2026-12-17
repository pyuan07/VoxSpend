import { Capacitor } from '@capacitor/core';
import { StatusBar, Style } from '@capacitor/status-bar';
import { SplashScreen } from '@capacitor/splash-screen';
import { App } from '@capacitor/app';
import { Haptics, ImpactStyle } from '@capacitor/haptics';
import { Keyboard } from '@capacitor/keyboard';
import i18n from '@/lib/i18n';

export class MobileService {
  private static instance: MobileService;

  public static getInstance(): MobileService {
    if (!MobileService.instance) {
      MobileService.instance = new MobileService();
    }
    return MobileService.instance;
  }

  /**
   * Check if the app is running on a mobile platform
   */
  public isMobile(): boolean {
    return Capacitor.isNativePlatform();
  }

  /**
   * Check if the app is running on Android
   */
  public isAndroid(): boolean {
    return Capacitor.getPlatform() === 'android';
  }

  /**
   * Check if the app is running on iOS
   */
  public isIOS(): boolean {
    return Capacitor.getPlatform() === 'ios';
  }

  /**
   * Initialize mobile-specific features
   */
  public async initialize(): Promise<void> {
    if (!this.isMobile()) return;

    try {
      // Hide splash screen
      await SplashScreen.hide();

      // Configure status bar
      await this.configureStatusBar();

      // Set up back button handling for Android
      if (this.isAndroid()) {
        this.setupAndroidBackButton();
      }
    } catch (error) {
      console.error('Error initializing mobile service:', error);
    }
  }

  /**
   * Configure the status bar appearance
   */
  private async configureStatusBar(): Promise<void> {
    try {
      // ThemeProvider has already applied the theme (child effects run first), so follow it here
      // instead of forcing a light status bar at every launch.
      await this.setStatusBarForTheme(document.documentElement.classList.contains('dark'));
      await StatusBar.show();
    } catch (error) {
      console.error('Error configuring status bar:', error);
    }
  }

  /**
   * Handle Android back button
   */
  private setupAndroidBackButton(): void {
    App.addListener('backButton', ({ canGoBack }) => {
      const currentPath = window.location.pathname;
      
      // Allow back navigation for most pages
      if (canGoBack && !this.isMainPage(currentPath)) {
        window.history.back();
      } else if (this.isMainPage(currentPath)) {
        // Show exit confirmation for main pages
        this.showExitConfirmation();
      } else {
        // Navigate to dashboard via SPA history without forcing a full reload
        window.history.pushState(null, '', '/dashboard');
        window.dispatchEvent(new PopStateEvent('popstate'));
      }
    });
  }

  /**
   * Check if current page is a main page (dashboard, login, etc.)
   */
  private isMainPage(path: string): boolean {
    const mainPages = ['/dashboard', '/login', '/register'];
    return mainPages.includes(path);
  }

  /**
   * Show exit confirmation dialog
   */
  private showExitConfirmation(): void {
    const confirmed = confirm(i18n.t('mobile.confirmExit'));
    if (confirmed) {
      App.exitApp();
    }
  }

  /**
   * Provide haptic feedback
   */
  public async hapticFeedback(style: 'light' | 'medium' | 'heavy' = 'light'): Promise<void> {
    if (!this.isMobile()) return;

    try {
      const impactStyle = style === 'light' ? ImpactStyle.Light : 
                         style === 'medium' ? ImpactStyle.Medium : ImpactStyle.Heavy;
      await Haptics.impact({ style: impactStyle });
    } catch (error) {
      console.error('Error providing haptic feedback:', error);
    }
  }

  /**
   * Set status bar style based on theme
   */
  public async setStatusBarForTheme(isDark: boolean): Promise<void> {
    if (!this.isMobile()) return;

    try {
      await StatusBar.setStyle({ 
        style: isDark ? Style.Dark : Style.Light 
      });
      await StatusBar.setBackgroundColor({ 
        color: isDark ? '#1f2937' : '#ffffff' 
      });
    } catch (error) {
      console.error('Error setting status bar for theme:', error);
    }
  }

  /**
   * Hide keyboard
   */
  public async hideKeyboard(): Promise<void> {
    if (!this.isMobile()) return;

    try {
      await Keyboard.hide();
    } catch (error) {
      console.error('Error hiding keyboard:', error);
    }
  }
}

// Export singleton instance
export const mobileService = MobileService.getInstance();