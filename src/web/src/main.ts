import { bootstrapApplication } from '@angular/platform-browser';
import { appConfig } from './app/app.config';
import { App } from './app/app';

// Summary:
// Frontend entry point. Starts Angular with App as the root component
// (it fills <app-root> in index.html) and appConfig as the app-wide setup
// (router, HTTP, startup data load). Startup errors go to the browser console.
bootstrapApplication(App, appConfig)
  .catch((err) => console.error(err));
