import { bootstrapApplication } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { AppComponent } from './app/components/app.component';
import { authInterceptor } from './app/services/auth.interceptor';
import { genericResponseInterceptor } from './app/services/generic-response.interceptor';
bootstrapApplication(AppComponent, { providers: [provideRouter([]), provideAnimationsAsync(), provideHttpClient(withInterceptors([authInterceptor, genericResponseInterceptor]))] }).catch(console.error);

