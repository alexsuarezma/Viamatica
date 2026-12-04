using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace StarterKit.Project.Migrations
{
    /// <inheritdoc />
    public partial class WidenEncryptedColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "NormalizedEmailAddress",
                table: "Users",
                type: "character varying(1100)",
                maxLength: 1100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(512)",
                oldMaxLength: 512);

            migrationBuilder.AlterColumn<string>(
                name: "EmailAddress",
                table: "Users",
                type: "character varying(1100)",
                maxLength: 1100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(512)",
                oldMaxLength: 512);

            migrationBuilder.AlterColumn<string>(
                name: "UserNameOrEmailAddress",
                table: "UserLoginAttempts",
                type: "character varying(1100)",
                maxLength: 1100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(512)",
                oldMaxLength: 512,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EmailAddress",
                table: "UserAccounts",
                type: "character varying(1100)",
                maxLength: 1100,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(512)",
                oldMaxLength: 512,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // ADVERTENCIA: revertir estrecha las columnas cifradas (1100 -> 512 -> 256 con EncryptSensitiveColumns).
            // Los valores cifrados (enc:v1:) son más largos que el texto original y PostgreSQL rechazará el cambio si
            // alguno excede el nuevo tamaño. Antes de revertir hay que DESCIFRAR los datos (con la misma
            // Encryption:Key) y volver a escribirlos en claro; revertir EncryptSensitiveColumns deja los valores
            // cifrados ilegibles para una versión sin converter.
            migrationBuilder.AlterColumn<string>(
                name: "NormalizedEmailAddress",
                table: "Users",
                type: "character varying(512)",
                maxLength: 512,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(1100)",
                oldMaxLength: 1100);

            migrationBuilder.AlterColumn<string>(
                name: "EmailAddress",
                table: "Users",
                type: "character varying(512)",
                maxLength: 512,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(1100)",
                oldMaxLength: 1100);

            migrationBuilder.AlterColumn<string>(
                name: "UserNameOrEmailAddress",
                table: "UserLoginAttempts",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1100)",
                oldMaxLength: 1100,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "EmailAddress",
                table: "UserAccounts",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(1100)",
                oldMaxLength: 1100,
                oldNullable: true);
        }
    }
}
