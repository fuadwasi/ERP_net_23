import { Component, afterNextRender, inject } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { DomLocalizationService } from './dom-localization.service';
import { ThemeService } from './theme.service';

@Component({
  selector: 'app-root',
  imports: [RouterOutlet],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  private readonly theme = inject(ThemeService);
  private readonly domLocalization = inject(DomLocalizationService);
  constructor() {
    void this.theme.loadRemote();
    afterNextRender(() => this.domLocalization.start());
  }
}
