# VoxSpend Mobile App Setup Guide

This guide covers how to run VoxSpend as a mobile app on Android devices and build APK files.

## Prerequisites

1. **Node.js & npm** - Already installed for React development
2. **Android Studio** - Required for Android development
   - Download from: https://developer.android.com/studio
   - Install Android SDK and command-line tools
   - Set up Android Virtual Device (AVD) for testing
3. **Java JDK 17** - Required for Android builds
   - Android Studio includes JDK, or install separately

## Quick Start

### 1. Install Dependencies
All mobile dependencies are already installed in the project:
- `@capacitor/core` - Core Capacitor runtime
- `@capacitor/android` - Android platform
- `@capacitor/cli` - Capacitor CLI tools
- Mobile plugins: status-bar, splash-screen, app, haptics, keyboard

### 2. Build and Run Commands

```bash
cd voxspend.client

# Build web assets and sync with mobile
npm run cap:build

# Open Android Studio to run on emulator/device
npm run cap:open:android

# Run directly on connected device (development)
npm run cap:run:android

# Run with live reload (development)
npm run mobile:dev
```

### 3. Building APK Files

```bash
# Development APK (debug)
npm run mobile:build

# Production APK (release)
npm run mobile:release
```

APK files will be located in:
- Debug: `android/app/build/outputs/apk/debug/app-debug.apk`
- Release: `android/app/build/outputs/bundle/release/app-release.aab`

## Mobile Features Implemented

### 🔧 Core Mobile Integration
- ✅ Capacitor configuration with Android platform
- ✅ Mobile-optimized build process
- ✅ Native app packaging capabilities

### 📱 Mobile-Specific Features
- ✅ **Status Bar Control** - Automatic styling based on theme
- ✅ **Splash Screen** - Branded loading screen on app launch
- ✅ **Back Button Handling** - Native Android back button behavior
- ✅ **Keyboard Management** - Automatic UI adjustments
- ✅ **Haptic Feedback** - Touch feedback for interactions
- ✅ **Safe Area Support** - Handles device notches and rounded corners

### 🎨 Mobile UI Enhancements
- ✅ **Touch-friendly tap targets** - Minimum 44px touch areas
- ✅ **Mobile-optimized forms** - Prevents zoom, improved input handling
- ✅ **Responsive navigation** - Already implemented with Tailwind CSS
- ✅ **Mobile-specific CSS** - Performance optimizations and mobile styles

### 🔗 Backend Integration
- ✅ **API Connectivity** - Configured for mobile app backend communication
- ✅ **Authentication** - JWT token handling for mobile sessions
- ✅ **Voice Recording** - Mobile-optimized voice transaction input

## Configuration Files

### capacitor.config.ts
```typescript
{
  appId: 'com.voxspend.app',
  appName: 'VoxSpend', 
  webDir: 'dist',
  server: {
    androidScheme: 'https' // Required for secure connections
  },
  plugins: {
    SplashScreen: { /* splash configuration */ },
    StatusBar: { /* status bar styling */ }
  }
}
```

### Mobile Service Integration
The `mobileService.ts` provides:
- Platform detection (mobile/web)
- Status bar control
- Android back button handling
- Keyboard management
- Haptic feedback utilities

## Development Workflow

### 1. Development Phase
```bash
# Start backend API (from project root)
cd VoxSpend.WebApi && dotnet run

# Start mobile development
cd voxspend.client
npm run mobile:dev
```

### 2. Testing on Device
1. Enable **Developer Options** on Android device
2. Enable **USB Debugging**
3. Connect device via USB
4. Run: `npm run cap:run:android`

### 3. Building for Distribution
```bash
# Create production build
npm run mobile:release

# APK location
android/app/build/outputs/bundle/release/app-release.aab
```

## Backend Configuration for Mobile

The mobile app is configured to connect to your backend API through environment variables and automatic configuration.

### Environment Configuration

1. **Copy the example environment file:**
   ```bash
   cp .env.mobile.example .env.mobile
   ```

2. **Configure your backend URL in `.env.mobile`:**
   ```bash
   # For Android Emulator (recommended for development)
   VITE_API_BASE_URL=http://10.0.2.2:5298/api
   
   # For Physical Device (replace with your computer's IP)
   VITE_API_BASE_URL=http://192.168.0.104:5298/api
   
   # For Production Server
   VITE_API_BASE_URL=https://your-domain.com/api
   
   # HTTPS Configuration
   VITE_USE_HTTPS=false  # Set to true for production
   ```

### Configuration Options

| Environment | Backend URL | HTTPS | Android Scheme |
|-------------|-------------|-------|----------------|
| **Development (Emulator)** | `http://10.0.2.2:5298/api` | `false` | `http` |
| **Development (Device)** | `http://192.168.0.104:5298/api` | `false` | `http` |
| **Production** | `https://your-domain.com/api` | `true` | `https` |

### Finding Your Computer's IP Address

For physical device testing, you need your computer's local IP:

**Windows:**
```bash
ipconfig | findstr IPv4
```

**macOS/Linux:**
```bash
ifconfig | grep inet
```

Use this IP in your `.env.mobile` file.

### Local Development Setup
- Backend runs on: `http://localhost:5298`
- Mobile app connects via configured environment variables
- Automatic HTTP/HTTPS scheme detection

## Troubleshooting

### Common Issues

**1. Java Version/Pattern Matching Errors**
- **Issue**: Capacitor requires Java 17+ for pattern matching features
- **Solution**: Mixed Java version approach (already configured)
  - App module: Java 11 compatibility  
  - Capacitor modules: Java 17 compatibility
  - Use Android Studio's embedded JDK (recommended)
    1. In Android Studio: File > Project Structure > SDK Location
    2. Check "Use embedded JDK"

**2. Android Gradle Plugin compatibility**
- **AGP 8.2.2** works with **Android Studio Iguana (2023.2.1)**
- **AGP 8.7.2** requires **Android Studio Meerkat (2024.2.1)**
- Update Android Studio or downgrade AGP version as needed

**3. Android SDK not found**
- Install Android Studio and SDK
- Set ANDROID_HOME environment variable
- Add SDK tools to PATH

**4. Cleartext HTTP traffic not permitted**
- **Issue**: Android blocks HTTP requests by default
- **Solution**: Already configured in `AndroidManifest.xml`
  ```xml
  <application android:usesCleartextTraffic="true">
  ```
- **For Production**: Use HTTPS and set `VITE_USE_HTTPS=true`

**5. Build fails with Gradle errors**
- Open project in Android Studio (recommended approach)
- Let it download dependencies and sync
- Use GUI: Build > Build Bundle(s)/APK(s) > Build APK(s)

**6. App crashes on device**
- Check device logs: `adb logcat | grep -i capacitor`
- Verify all plugins are properly installed
- Check network connectivity to backend API

**7. API connection fails**
- Verify backend is running on configured port
- Check `.env.mobile` configuration
- For devices: ensure your computer's IP is reachable
- Check firewall settings allowing port 5298

**6. UI not mobile-optimized**
- Ensure mobile.css is imported
- Check viewport meta tag in index.html
- Verify safe area CSS variables are applied

### Debugging Tools

```bash
# Check Capacitor configuration
npx cap doctor

# View device logs
adb logcat | grep -i capacitor

# List connected devices
adb devices

# Install APK manually
adb install path/to/app.apk
```

## Next Steps for Production

1. **App Store Preparation**
   - Create signed release builds
   - Configure app icons and metadata
   - Set up Google Play Console

2. **Performance Optimization**
   - Implement code splitting
   - Optimize bundle size
   - Add offline capabilities

3. **Additional Mobile Features**
   - Push notifications
   - Biometric authentication
   - Camera integration for receipt scanning
   - GPS location services

## Commands Reference

```bash
# Core Commands
npm run cap:build          # Build and sync
npm run cap:open:android   # Open Android Studio
npm run cap:run:android    # Run on device/emulator
npm run mobile:dev         # Development with live reload
npm run mobile:build       # Build debug APK
npm run mobile:release     # Build release bundle

# Capacitor Commands
npx cap sync               # Sync web assets
npx cap run android        # Run on Android
npx cap open android       # Open Android Studio
npx cap doctor            # Check setup
```

## Configuration Summary

### Files Modified for Mobile Support

1. **Environment Configuration:**
   - `.env.mobile` - Mobile-specific environment variables
   - `.env.mobile.example` - Template for configuration

2. **Mobile Configuration:**
   - `src/config/mobile.config.ts` - Mobile configuration logic
   - `capacitor.config.ts` - Capacitor configuration with environment support

3. **Android Configuration:**
   - `android/app/src/main/AndroidManifest.xml` - Added `usesCleartextTraffic="true"`

4. **API Client:**
   - `src/services/api/apiClient.ts` - Updated to use mobile configuration

### Key Configuration Points

- **Backend URL**: Configurable via `VITE_API_BASE_URL`
- **HTTPS Support**: Configurable via `VITE_USE_HTTPS`
- **Automatic Detection**: App detects mobile vs web environment
- **Security**: HTTP allowed in development, HTTPS enforced in production

Your VoxSpend React app is now fully configured for mobile development and APK generation! 🚀📱