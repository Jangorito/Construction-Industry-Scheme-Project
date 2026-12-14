import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

// Summary (app.ts + app.html):
// Root component (selector 'app-root', fills <app-root> in index.html).
// app.html = the app's permanent frame: nav bar + <router-outlet />, where the
// current page (from app.routes.ts) is inserted.
// routerLink = navigate without reloading the page.
// routerLinkActive="nav-link-active" adds that CSS class to the link for the
// current page, so the nav highlights "you are here".

@Component({
  selector: 'app-root',
  imports: [RouterOutlet, RouterLink, RouterLinkActive],
  templateUrl: './app.html',
  styleUrl: './app.css'
})
export class App {
}
