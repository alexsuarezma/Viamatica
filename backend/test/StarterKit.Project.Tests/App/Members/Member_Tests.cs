using System;
using Shouldly;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.ValueObjects;
using Xunit;

namespace StarterKit.Project.Tests.App.Members
{
    public class Member_Tests
    {
        private static readonly DateOnly Today = new(2026, 12, 4);
        private const string ValidAddress = "Av. 9 de Octubre 123 y Malecón";

        [Fact]
        public void Registro_valido()
        {
            var member = Register(birthDate: Today.AddYears(-16));

            member.IsActive.ShouldBeTrue();
            member.RegistrationDate.ShouldBe(Today);
            member.Email.ShouldBe("socio@correo.com");
            member.Identification.Value.ShouldBe("0912345678");
        }

        [Fact]
        public void Edad_minima_16_a_la_fecha_de_registro()
        {
            Should.Throw<BusinessRuleException>(() => Register(birthDate: Today.AddYears(-16).AddDays(1)))
                .Key.ShouldBe("MemberTooYoung");
        }

        [Fact]
        public void Edad_al_editar_se_valida_contra_la_fecha_de_registro()
        {
            var member = Register(birthDate: Today.AddYears(-30));
            Should.Throw<BusinessRuleException>(() => member.UpdateDetails(
                    "Ana", "Pérez", Today.AddYears(-15), "socio@correo.com", Phone("0991234567"), ValidAddress, Contact("0987654321")))
                .Key.ShouldBe("MemberTooYoung");
        }

        [Theory]
        [InlineData("Calle corta 1")] // 13
        [InlineData("               a")] // sólo 1 tras recortar
        public void Direccion_de_15_a_120(string address)
        {
            Should.Throw<BusinessRuleException>(() => Register(address: address)).Key.ShouldBe("AddressLengthInvalid");
            Should.Throw<BusinessRuleException>(() => Register(address: new string('x', 121))).Key.ShouldBe("AddressLengthInvalid");
        }

        [Fact]
        public void Telefono_de_emergencia_distinto()
        {
            Should.Throw<BusinessRuleException>(() => Register(emergencyPhone: "0991234567")).Key.ShouldBe("EmergencyPhoneEqualsPhone");
        }

        [Fact]
        public void Correo_valido()
        {
            Should.Throw<BusinessRuleException>(() => Register(email: "no-es-correo")).Key.ShouldBe("InvalidEmailAddress");
        }

        [Fact]
        public void Restaurar_socio_eliminado()
        {
            var member = Register(birthDate: Today.AddYears(-20));
            member.IsDeleted = true;
            member.DeletionTime = DateTime.UtcNow;
            member.Deactivate();

            var later = Today.AddYears(1);
            member.Restore("Luis", "Mora", Today.AddYears(-25), "luis@correo.com", Phone("0991111111"), ValidAddress, Contact("0992222222"), later);

            member.IsDeleted.ShouldBeFalse();
            member.DeletionTime.ShouldBeNull();
            member.IsActive.ShouldBeTrue();
            member.RegistrationDate.ShouldBe(later);
            member.FirstName.ShouldBe("Luis");
            member.Identification.Value.ShouldBe("0912345678");
        }

        [Fact]
        public void Restaurar_invalido_no_cambia_la_fecha_de_registro()
        {
            var member = Register(birthDate: Today.AddYears(-20));
            member.IsDeleted = true;

            Should.Throw<BusinessRuleException>(() => member.Restore(
                "Luis", "Mora", Today.AddYears(-10), "luis@correo.com", Phone("0991111111"), ValidAddress, Contact("0992222222"), Today.AddYears(1)));
            member.RegistrationDate.ShouldBe(Today);
            member.IsDeleted.ShouldBeTrue();
        }

        [Fact]
        public void Edicion_invalida_no_deja_datos_a_medias()
        {
            var member = Register();
            Should.Throw<ArgumentException>(() => member.UpdateDetails(
                "Luis", new string('x', 51), Today.AddYears(-30), "luis@correo.com", Phone("0991111111"), ValidAddress, Contact("0992222222")));

            member.FirstName.ShouldBe("Ana");
            member.Email.ShouldBe("socio@correo.com");
            member.Phone.Value.ShouldBe("0991234567");
        }

        [Theory]
        [InlineData("2010-12-04", "2026-12-04", 16)]
        [InlineData("2010-12-05", "2026-12-04", 15)]
        [InlineData("2008-02-29", "2026-02-28", 17)]
        [InlineData("2008-02-29", "2026-03-01", 18)]
        public void Edad_cumplida(string birth, string at, int expected)
        {
            Member.AgeAt(DateOnly.Parse(birth), DateOnly.Parse(at)).ShouldBe(expected);
        }

        private static Member Register(
            DateOnly? birthDate = null,
            string address = ValidAddress,
            string emergencyPhone = "0987654321",
            string email = " Socio@Correo.com ")
        {
            return Member.Register(
                "Ana", "Pérez", Identification.Create("0912345678"), birthDate ?? Today.AddYears(-20), email,
                Phone("0991234567"), address, Contact(emergencyPhone), Today);
        }

        private static MobilePhone Phone(string value) => MobilePhone.Create(value);

        private static EmergencyContact Contact(string phone) => EmergencyContact.Create("María Pérez", Phone(phone));
    }
}
