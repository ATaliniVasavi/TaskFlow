import { Component, Input } from '@angular/core';
import { Summary } from '../models/taskflow.models';

@Component({
  selector: 'tf-overview-page',
  standalone: true,
  templateUrl: './overview-page.component.html',
  styleUrl: './overview-page.component.css'
})
export class OverviewPageComponent {
  @Input() summary: Summary | null = null;
}
