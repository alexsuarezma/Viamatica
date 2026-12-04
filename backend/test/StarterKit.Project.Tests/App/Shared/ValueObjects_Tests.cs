using System;
using Shouldly;
using StarterKit.Project.App.Attention.Tickets;
using StarterKit.Project.App.Members.Members;
using StarterKit.Project.App.Shared.Domain;
using StarterKit.Project.App.Shared.ValueObjects;
using Xunit;

namespace StarterKit.Project.Tests.App.Shared
{
    public class ValueObjects_Tests
    {
        [Theory]
        [InlineData("0912345678")]
        [InlineData("0912345678001")]
        [InlineData("  1712345678  ")]
        public void Identification_valida(string value)
        {
            Identification.Create(value).Value.ShouldBe(value.Trim());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("091234567")] // 9
        [InlineData("09123456780012")] // 14
        [InlineData("09123A5678")]
        [InlineData("0912 345678")]
        [InlineData("٠٩١٢٣٤٥٦٧٨")] // dígitos arábigo-índicos: \d los aceptaría
        public void Identification_invalida(string value)
        {
            Should.Throw<BusinessRuleException>(() => Identification.Create(value)).Key.ShouldBe("InvalidIdentification");
        }

        [Fact]
        public void Identification_igualdad_por_valor()
        {
            Identification.Create("0912345678").ShouldBe(Identification.Create(" 0912345678"));
        }

        [Theory]
        [InlineData("0991234567")]
        [InlineData(" 0987654321 ")]
        public void MobilePhone_valido(string value)
        {
            MobilePhone.Create(value).Value.ShouldBe(value.Trim());
        }

        [Theory]
        [InlineData(null)]
        [InlineData("0891234567")]
        [InlineData("099123456")]
        [InlineData("09912345678")]
        [InlineData("+593991234567")]
        public void MobilePhone_invalido(string value)
        {
            Should.Throw<BusinessRuleException>(() => MobilePhone.Create(value)).Key.ShouldBe("InvalidMobilePhone");
        }

        [Fact]
        public void EmergencyContact_exige_nombre()
        {
            Should.Throw<ArgumentException>(() => EmergencyContact.Create("  ", MobilePhone.Create("0991234567")));
            EmergencyContact.Create(" Ana ", MobilePhone.Create("0991234567")).Name.ShouldBe("Ana");
        }

        [Theory]
        [InlineData("INS", 1, "INS0001")]
        [InlineData("PAG", 42, "PAG0042")]
        [InlineData("cpl", 9999, "CPL9999")]
        public void TicketCode_formato(string type, int number, string expected)
        {
            var code = TicketCode.From(type, number);
            code.Value.ShouldBe(expected);
            code.Prefix.ShouldBe(expected.Substring(0, 3));
            code.Number.ShouldBe(number);
        }

        [Fact]
        public void TicketCode_agotado_despues_de_9999()
        {
            Should.Throw<BusinessRuleException>(() => TicketCode.From("INS", 10000)).Key.ShouldBe("TicketSequenceExhausted");
        }

        [Theory]
        [InlineData("INS000")]
        [InlineData("INS0000")]
        [InlineData("IN10001")]
        [InlineData("ins0001")]
        [InlineData("INS0001\n")]
        [InlineData(" INS0001")]
        public void TicketCode_parse_invalido(string value)
        {
            Should.Throw<ArgumentException>(() => TicketCode.Parse(value));
        }
    }
}
