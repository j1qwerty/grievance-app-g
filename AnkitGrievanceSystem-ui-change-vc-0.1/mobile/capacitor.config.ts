import type { CapacitorConfig } from '@capacitor/cli';
const config: CapacitorConfig = {
  appId: 'in.spratech.grievance',
  appName: 'Grievance Connect',
  webDir: 'dist',
  server: { androidScheme: 'https', iosScheme: 'https', cleartext: true },
  android: { allowMixedContent: true },
};
export default config;
