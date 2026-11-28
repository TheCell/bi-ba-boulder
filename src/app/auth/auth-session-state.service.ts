import { computed, Injectable, signal } from '@angular/core';
import { Subject } from 'rxjs';
import { BffUserClaim } from './bff-auth.service';

@Injectable({
  providedIn: 'root'
})
export class AuthSessionStateService {
  private claims = signal<BffUserClaim[]>([]);
  private _isLoggedIn = signal(false);

  public authStateChanged$ = new Subject<boolean>();
  public isLoggedIn = computed(() => this._isLoggedIn());

  public isAdmin = computed(() => {
    return (
      this._isLoggedIn() && this.claims().some((claim) => claim.type.includes('claims/role') && claim.value === 'admin')
    );
  });

  public canManageContent = computed(() => {
    const claims = this.claims();
    return (
      this._isLoggedIn() &&
      (claims.some((claim) => claim.type.includes('claims/role') && claim.value === 'contentadmin') ||
        claims.some((claim) => claim.type.includes('claims/role') && claim.value === 'admin'))
    );
  });

  public setAuthenticated(claims: BffUserClaim[]): void {
    this.claims.set(claims);
    this.setAuthenticatedFlag(true);
  }

  public setUnauthenticated(): void {
    this.claims.set([]);
    this.setAuthenticatedFlag(false);
  }

  public getClaimValue(type: string): string | undefined {
    const claim = this.claims().find((item) => item.type === type);
    return claim?.value;
  }

  private setAuthenticatedFlag(isAuthenticated: boolean): void {
    if (this._isLoggedIn() === isAuthenticated) {
      return;
    }

    this._isLoggedIn.set(isAuthenticated);
    this.authStateChanged$.next(isAuthenticated);
  }
}
