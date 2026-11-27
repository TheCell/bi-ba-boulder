import { ChangeDetectionStrategy, Component, inject, OnInit, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BlocDto, InteractiveMapLineDto, LinesService, SectorDto } from '@api-net/index';
import { CommonOverview } from '../../core/common-overview/common-overview';
import { InteractiveMap } from './interactive-map/interactive-map';
import { AuthSessionStateService } from '../../auth/auth-session-state.service';

@Component({
  selector: 'app-sector',
  imports: [RouterLink, CommonOverview, InteractiveMap],
  templateUrl: './sector.component.html',
  styleUrl: './sector.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class SectorComponent implements OnInit {
  private activatedRoute = inject(ActivatedRoute);
  private authSessionStateService = inject(AuthSessionStateService);
  private linesService = inject(LinesService);

  public sector: SectorDto;
  public blocs = signal<BlocDto[]>([]);
  public lines = signal<InteractiveMapLineDto[]>([]);
  public readonly outdoorAreaId: string | null;

  public constructor() {
    this.blocs.set(this.activatedRoute.snapshot.data['blocs']);
    this.sector = this.activatedRoute.snapshot.data['sector'];
    this.outdoorAreaId = this.activatedRoute.snapshot.paramMap.get('outdoorAreaId');
  }

  public ngOnInit(): void {
    this.linesService.getLinesBySector(this.sector.id).subscribe((lines) => {
      this.lines.set(lines);
    });
  }
}
