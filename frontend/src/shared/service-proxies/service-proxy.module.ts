import { NgModule } from '@angular/core';

import * as ApiServiceProxies from './service-proxies';

@NgModule({
    providers: [
        ApiServiceProxies.AccountServiceProxy,
        ApiServiceProxies.AttentionServiceProxy,
        ApiServiceProxies.AttentionStatusServiceProxy,
        ApiServiceProxies.AttentionTypeServiceProxy,
        ApiServiceProxies.BenefitServiceProxy,
        ApiServiceProxies.ConfigurationServiceProxy,
        ApiServiceProxies.DashboardServiceProxy,
        ApiServiceProxies.DeskAssignmentServiceProxy,
        ApiServiceProxies.DeskSessionServiceProxy,
        ApiServiceProxies.FrontDeskServiceProxy,
        ApiServiceProxies.MemberServiceProxy,
        ApiServiceProxies.MembershipServiceProxy,
        ApiServiceProxies.MembershipStatusServiceProxy,
        ApiServiceProxies.MenuServiceProxy,
        ApiServiceProxies.PaymentMethodServiceProxy,
        ApiServiceProxies.PaymentServiceProxy,
        ApiServiceProxies.PlanServiceProxy,
        ApiServiceProxies.RoleServiceProxy,
        ApiServiceProxies.SessionServiceProxy,
        ApiServiceProxies.TicketServiceProxy,
        ApiServiceProxies.TokenAuthServiceProxy,
        ApiServiceProxies.UserAdministrationServiceProxy,
        ApiServiceProxies.UserServiceProxy,
        ApiServiceProxies.UserSessionServiceProxy,
        ApiServiceProxies.UserStatusServiceProxy,
        ApiServiceProxies.WelcomeServiceProxy
    ]
})
export class ServiceProxyModule { }
