import { Routes } from '@angular/router';
import { HomeComponent } from './home/home.component';
import { SectorsListComponent } from './outdoors/sectors-list/sectors-list.component';
import { sectorResolver, sectorsResolver } from './core/resolvers/sector.resolver';
import { SectorComponent } from './outdoors/sector/sector.component';
import { blocResolver, blocsOfSectorResolver } from './core/resolvers/bloc.resolver';
import { SpraywallComponent } from './spraywalls/spraywall/spraywall.component';
import { PrivacyPolicyComponent } from './legal/privacy-policy/privacy-policy.component';
import { TermsComponent } from './legal/terms.component/terms.component';
import { SpraywallEditor } from './spraywalls/spraywall-editor/spraywall-editor';
import { spraywallProblemResolver } from './core/resolvers/spraywall-problem.resolver';
import { OutdoorBloc } from './outdoors/outdoor-bloc/outdoor-bloc';
import { OutdoorEditor } from './outdoors/outdoor-editor/outdoor-editor';
import { lineBySectorResolver, lineResolver } from './core/resolvers/line.resolver';
import { ChangelogComponent } from './changelog/changelog.component';
import { OutdoorAreaOverview } from './outdoors/outdoor-area-overview/outdoor-area-overview';
import { outdoorAreaResolver } from './core/resolvers/outdoor-area.resolver';
import { BoulderGymOverview } from './indoors/boulder-gym-overview/boulder-gym-overview';
import { boulderGymResolver } from './core/resolvers/boulder-gym.resolver';
import { shareGymGuard, shareOutdoorGuard } from './core/guards/share-guard';
import { NotFound } from './navigation/not-found/not-found';
import { contentAdminGuard } from './core/guards/content-admin.guard';
import { UriAliases } from './admin/uri-aliases/uri-aliases';
import { BoulderGymsAdmin } from './admin/boulder-gyms/boulder-gyms-admin';
import { OutdoorAreasAdmin } from './admin/outdoor-areas/outdoor-areas-admin';
import { SectorsAdmin } from './admin/sectors/sectors-admin';
import { BlocsAdmin } from './admin/blocs/blocs-admin';
import { spraywallResolver } from './core/resolvers/spraywall.resolver';
import { SpraywallsAdmin } from './admin/spraywalls/spraywalls-admin';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'home' },
  { path: 'home', component: HomeComponent },
  { path: 'privacy-policy', component: PrivacyPolicyComponent },
  { path: 'terms', component: TermsComponent },
  { path: 'changelog', component: ChangelogComponent },
  { path: 'share-gym/:alias', canActivate: [shareGymGuard], component: BoulderGymOverview },
  { path: 'share-outdoors/:alias', canActivate: [shareOutdoorGuard], component: OutdoorAreaOverview },
  {
    path: 'sectors',
    pathMatch: 'full',
    component: SectorsListComponent,
    resolve: {
      sectors: sectorsResolver
    }
  },
  {
    path: 'outdoor-area/:outdoorAreaId',
    component: OutdoorAreaOverview,
    resolve: {
      outdoorArea: outdoorAreaResolver
    }
  },
  {
    path: 'boulder-gym/:boulderGymId',
    component: BoulderGymOverview,
    resolve: {
      boulderGym: boulderGymResolver
    }
  },
  {
    path: 'outdoor-area/:outdoorAreaId/sector/:sectorId',
    component: SectorComponent,
    resolve: {
      outdoorArea: outdoorAreaResolver,
      blocs: blocsOfSectorResolver,
      lines: lineBySectorResolver,
      sector: sectorResolver
    }
  },
  {
    path: 'outdoor-area/:outdoorAreaId/sector/:sectorId/bloc/:id',
    component: OutdoorBloc,
    resolve: {
      outdoorArea: outdoorAreaResolver,
      blocs: blocsOfSectorResolver,
      sector: sectorResolver,
      bloc: blocResolver
    }
  },
  {
    path: 'sectors/:sectorId',
    component: SectorComponent,
    resolve: {
      blocs: blocsOfSectorResolver,
      lines: lineBySectorResolver,
      sector: sectorResolver
    }
  },
  {
    path: 'bloc/:id',
    component: OutdoorBloc,
    resolve: {
      bloc: blocResolver
    }
  },
  {
    path: 'bloc-editor/:id/:lineId',
    component: OutdoorEditor,
    resolve: {
      bloc: blocResolver,
      line: lineResolver
    }
  },
  {
    path: 'bloc-editor/:id',
    component: OutdoorEditor,
    resolve: {
      bloc: blocResolver
    }
  },
  {
    path: 'spraywall/:id',
    component: SpraywallComponent,
    resolve: {
      spraywall: spraywallResolver
    }
  },
  {
    path: 'spraywall-editor/:spraywallId/:problemId',
    component: SpraywallEditor,
    resolve: {
      spraywall: spraywallResolver,
      spraywallProblem: spraywallProblemResolver
    }
  },
  {
    path: 'spraywall-editor/:spraywallId',
    component: SpraywallEditor,
    resolve: {
      spraywall: spraywallResolver
    }
  },
  {
    path: 'admin/uri-aliases',
    canActivate: [contentAdminGuard],
    component: UriAliases
  },
  {
    path: 'admin/boulder-gyms',
    canActivate: [contentAdminGuard],
    component: BoulderGymsAdmin
  },
  {
    path: 'admin/spraywalls',
    canActivate: [contentAdminGuard],
    component: SpraywallsAdmin
  },
  {
    path: 'admin/outdoor-areas',
    canActivate: [contentAdminGuard],
    component: OutdoorAreasAdmin
  },
  {
    path: 'admin/sectors',
    canActivate: [contentAdminGuard],
    component: SectorsAdmin
  },
  {
    path: 'admin/blocs',
    canActivate: [contentAdminGuard],
    component: BlocsAdmin
  },
  {
    path: 'not-found',
    component: NotFound
  },
  {
    path: '**',
    component: NotFound
  }
];
