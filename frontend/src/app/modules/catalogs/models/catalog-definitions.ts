import { Injector } from '@angular/core';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { VmCatalogConfig, VmCatalogDataSource, VmCatalogItem, VmCatalogKey, VmCatalogSaveInput } from '@shared/design-system';
import {
  AttentionStatusServiceProxy,
  AttentionTypeServiceProxy,
  Int32CreateOrEditCatalogDto,
  MembershipStatusServiceProxy,
  PaymentMethodServiceProxy,
  StringCreateOrEditCatalogDto,
  UserStatusServiceProxy
} from '@shared/service-proxies/service-proxies';

/** Rutas de `CATALOGS_ROUTES` (coinciden con la semilla del menú). */
export type CatalogKind = 'user-statuses' | 'attention-types' | 'attention-statuses' | 'membership-statuses' | 'payment-methods';

/** Forma común de cualquier `CatalogDto<TKey>` generado por NSwag. */
interface CatalogDtoLike<TKey> {
  id: TKey | undefined;
  description: string | undefined;
  isActive: boolean;
  isSystem: boolean;
  code?: string | undefined;
}

/** Firma común de los proxies de catálogo (`CatalogAppServiceBase`). */
interface CatalogProxy<TKey, TDto extends CatalogDtoLike<TKey>, TInput> {
  getAll(
    isActive: boolean | undefined,
    filter: string | undefined,
    sorting: string | undefined,
    skipCount: number | undefined,
    maxResultCount: number | undefined
  ): Observable<{ items: TDto[] | undefined; totalCount: number }>;
  getForEdit(id: TKey | undefined): Observable<TDto>;
  createOrEdit(body: TInput | undefined): Observable<TDto>;
  delete(id: TKey | undefined): Observable<void>;
}

function toItem<TKey extends VmCatalogKey>(dto: CatalogDtoLike<TKey>): VmCatalogItem {
  return {
    id: dto.id ?? '',
    description: dto.description ?? '',
    isActive: dto.isActive,
    isSystem: dto.isSystem,
    code: dto.code
  };
}

function dataSource<TKey extends VmCatalogKey, TDto extends CatalogDtoLike<TKey>, TInput>(
  proxy: CatalogProxy<TKey, TDto, TInput>,
  toInput: (input: VmCatalogSaveInput) => TInput
): VmCatalogDataSource {
  return {
    getAll: (q) =>
      proxy
        .getAll(q.isActive, q.filter, q.sorting, q.skipCount, q.maxResultCount)
        .pipe(map((r) => ({ items: (r.items ?? []).map(toItem), totalCount: r.totalCount }))),
    getForEdit: (id) => proxy.getForEdit(id as TKey).pipe(map(toItem)),
    createOrEdit: (input) => proxy.createOrEdit(toInput(input)).pipe(map(toItem)),
    delete: (id) => proxy.delete(id as TKey)
  };
}

const toStringInput = (input: VmCatalogSaveInput): StringCreateOrEditCatalogDto =>
  new StringCreateOrEditCatalogDto({
    id: input.id === null ? undefined : String(input.id),
    isNew: input.isNew,
    description: input.description,
    isActive: input.isActive,
    code: input.code
  });

const toInt32Input = (input: VmCatalogSaveInput): Int32CreateOrEditCatalogDto =>
  new Int32CreateOrEditCatalogDto({
    id: input.id === null ? 0 : Number(input.id),
    isNew: input.isNew,
    description: input.description,
    isActive: input.isActive,
    code: input.code
  });

/** Configuración de `vm-catalog-page` para cada catálogo (longitudes = `MaxDescriptionLengthValue` del backend). */
export function buildCatalogConfig(kind: CatalogKind, injector: Injector): VmCatalogConfig {
  switch (kind) {
    case 'user-statuses':
      return {
        title: 'Menu.UserStatuses',
        permission: 'Pages.Security.UserStatuses',
        keyType: 'text3',
        newLabel: 'Catalog.NewUserStatus',
        descriptionMaxLength: 50,
        dataSource: dataSource(injector.get(UserStatusServiceProxy), toStringInput)
      };
    case 'attention-types':
      return {
        title: 'Menu.AttentionTypes',
        permission: 'Pages.Attention.AttentionTypes',
        keyType: 'text3',
        newLabel: 'Catalog.NewAttentionType',
        descriptionMaxLength: 100,
        dataSource: dataSource(injector.get(AttentionTypeServiceProxy), toStringInput)
      };
    case 'attention-statuses':
      return {
        title: 'Menu.AttentionStatuses',
        permission: 'Pages.Attention.AttentionStatuses',
        keyType: 'auto-int',
        hasCode: true,
        newLabel: 'Catalog.NewAttentionStatus',
        descriptionMaxLength: 30,
        dataSource: dataSource(injector.get(AttentionStatusServiceProxy), toInt32Input)
      };
    case 'membership-statuses':
      return {
        title: 'Menu.MembershipStatuses',
        permission: 'Pages.Memberships.MembershipStatuses',
        keyType: 'text3',
        newLabel: 'Catalog.NewMembershipStatus',
        descriptionMaxLength: 50,
        dataSource: dataSource(injector.get(MembershipStatusServiceProxy), toStringInput)
      };
    case 'payment-methods':
      return {
        title: 'Menu.PaymentMethods',
        permission: 'Pages.Memberships.PaymentMethods',
        keyType: 'auto-int',
        hasActive: true,
        newLabel: 'Catalog.NewPaymentMethod',
        descriptionMaxLength: 50,
        dataSource: dataSource(injector.get(PaymentMethodServiceProxy), toInt32Input)
      };
  }
}
