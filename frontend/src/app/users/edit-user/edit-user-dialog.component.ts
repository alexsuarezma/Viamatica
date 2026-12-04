import {
  Component,
  Injector,
  OnInit,
  EventEmitter,
  Output,
  ChangeDetectorRef
} from '@angular/core';
import { BsModalRef } from 'ngx-bootstrap/modal';
import { forEach as _forEach, includes as _includes, map as _map } from 'lodash-es';
import { AppComponentBase } from '@shared/app-component-base';
import {
  UserServiceProxy,
  UserDto,
  RoleDto
} from '@shared/service-proxies/service-proxies';
import { AbpValidationError } from '@shared/components/validation/abp-validation.api';
import { USER_NAME_MAX_LENGTH, USER_NAME_MIN_LENGTH, USER_NAME_PATTERN } from '@shared/helpers/user-validation';

@Component({
  templateUrl: './edit-user-dialog.component.html'
})
export class EditUserDialogComponent extends AppComponentBase
  implements OnInit {
  saving = false;
  user = new UserDto();
  roles: RoleDto[] = [];
  checkedRolesMap: { [key: string]: boolean } = {};
  id: number;
  originalUserName = '';

  readonly userNameMinLength = USER_NAME_MIN_LENGTH;
  readonly userNameMaxLength = USER_NAME_MAX_LENGTH;
  readonly userNamePattern = USER_NAME_PATTERN;

  userNameValidationErrors: Partial<AbpValidationError>[] = [
    { name: 'pattern', localizationKey: 'UserNameRulesMessage' },
  ];
  emailValidationErrors: Partial<AbpValidationError>[] = [
    { name: 'pattern', localizationKey: 'InvalidEmailAddress' },
  ];

  @Output() onSave = new EventEmitter<any>();

  constructor(
    injector: Injector,
    public _userService: UserServiceProxy,
    public bsModalRef: BsModalRef,
    private cd: ChangeDetectorRef
  ) {
    super(injector);
  }

  ngOnInit(): void {
    this._userService.get(this.id).subscribe((result) => {
      this.user = result;
      this.originalUserName = result.userName;

      this._userService.getRoles().subscribe((result2) => {
        this.roles = result2.items;
        this.setInitialRolesStatus();
        this.cd.detectChanges();
      });
    });
  }

  setInitialRolesStatus(): void {
    _map(this.roles, (item) => {
      this.checkedRolesMap[item.normalizedName] = this.isRoleChecked(
        item.normalizedName
      );
    });
  }

  isRoleChecked(normalizedName: string): boolean {
    return _includes(this.user.roleNames, normalizedName);
  }

  onRoleChange(role: RoleDto, $event) {
    this.checkedRolesMap[role.normalizedName] = $event.target.checked;
  }

  /** Las reglas del nombre de usuario sólo se exigen si se modifica. */
  get userNameChanged(): boolean {
    return this.user.userName !== this.originalUserName;
  }

  get initials(): string {
    return `${this.user.name?.charAt(0) ?? ''}${this.user.surname?.charAt(0) ?? ''}`.toUpperCase();
  }

  get checkedRolesCount(): number {
    return Object.values(this.checkedRolesMap).filter((checked) => checked).length;
  }

  getCheckedRoles(): string[] {
    const roles: string[] = [];
    _forEach(this.checkedRolesMap, function (value, key) {
      if (value) {
        roles.push(key);
      }
    });
    return roles;
  }

  save(): void {
    this.saving = true;

    this.user.roleNames = this.getCheckedRoles();

    this._userService.update(this.user).subscribe(
      () => {
        this.notify.info(this.l('SavedSuccessfully'));
        this.bsModalRef.hide();
        this.onSave.emit();
      },
      () => {
        this.saving = false;
      }
    );
  }
}
