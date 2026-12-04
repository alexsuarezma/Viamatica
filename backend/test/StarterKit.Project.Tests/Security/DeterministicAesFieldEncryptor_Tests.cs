using System;
using System.Security.Cryptography;
using Shouldly;
using StarterKit.Project.App.Shared.Security;
using StarterKit.Project.EntityFrameworkCore.Encryption;
using Xunit;

namespace StarterKit.Project.Tests.Security
{
    public class DeterministicAesFieldEncryptor_Tests
    {
        private readonly DeterministicAesFieldEncryptor _sut = new(TestEncryption.Key);

        [Fact]
        public void Encrypt_Is_Deterministic_And_Prefixed()
        {
            var a = _sut.Encrypt("admin@viamatica.com");
            var b = _sut.Encrypt("admin@viamatica.com");

            a.ShouldBe(b);
            a.ShouldStartWith(FieldEncryptionConsts.Prefix);
            a.ShouldNotContain("viamatica");
        }

        [Fact]
        public void Different_Plaintexts_Give_Different_Ciphertexts()
        {
            _sut.Encrypt("a@x.com").ShouldNotBe(_sut.Encrypt("b@x.com"));
        }

        [Theory]
        [InlineData("admin@viamatica.com")]
        [InlineData("ÁÉÍ ñ 1234567890")]
        [InlineData("x")]
        public void RoundTrip_Returns_Original(string plain)
        {
            _sut.Decrypt(_sut.Encrypt(plain)).ShouldBe(plain);
        }

        [Fact]
        public void Encrypt_Always_Encrypts_Even_Prefixed_User_Input()
        {
            const string malicious = "enc:v1:a@b.co";

            var stored = _sut.Encrypt(malicious);

            stored.ShouldNotBe(malicious);
            stored.ShouldStartWith(FieldEncryptionConsts.Prefix);
            _sut.Decrypt(stored).ShouldBe(malicious); // se lee sin error y devuelve lo que escribió el usuario
        }

        [Fact]
        public void EncryptIfPlain_Leaves_Valid_Ciphertext_Unchanged()
        {
            var once = _sut.Encrypt("1712345678");
            _sut.EncryptIfPlain(once).ShouldBe(once);
        }

        [Fact]
        public void EncryptIfPlain_Encrypts_Plain_And_Fake_Prefixed_Values()
        {
            var plain = _sut.EncryptIfPlain("user@x.com");
            plain.ShouldStartWith(FieldEncryptionConsts.Prefix);
            _sut.Decrypt(plain).ShouldBe("user@x.com");

            var fake = _sut.EncryptIfPlain("enc:v1:a@b.co");
            fake.ShouldNotBe("enc:v1:a@b.co");
            _sut.Decrypt(fake).ShouldBe("enc:v1:a@b.co");
        }

        [Fact]
        public void EncryptIfPlain_Reencrypts_Ciphertext_Of_Another_Key()
        {
            var other = new DeterministicAesFieldEncryptor(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));
            var foreign = other.Encrypt("user@x.com");

            var result = _sut.EncryptIfPlain(foreign);

            result.ShouldNotBe(foreign);
            _sut.Decrypt(result).ShouldBe(foreign);
        }

        [Fact]
        public void Decrypt_With_Wrong_Key_Throws_Without_Leaking_Value()
        {
            var other = new DeterministicAesFieldEncryptor(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

            // Se repite para cubrir el caso en que el relleno CBC resulte válido por azar (~1/256).
            for (var i = 0; i < 50; i++)
            {
                var cipher = other.Encrypt("secret" + i + "@x.com");
                var ex = Should.Throw<CryptographicException>(() => _sut.Decrypt(cipher));
                ex.Message.ShouldNotContain("secret");
            }
        }

        [Fact]
        public void Decrypt_Of_Tampered_Value_Throws()
        {
            var cipher = _sut.Encrypt("tamper@x.com");
            var payload = Convert.FromBase64String(cipher.Substring(FieldEncryptionConsts.Prefix.Length));

            // Altera un byte en el IV y otro en el cifrado.
            foreach (var index in new[] { 3, payload.Length - 1 })
            {
                var copy = (byte[])payload.Clone();
                copy[index] ^= 0x01;
                var tampered = FieldEncryptionConsts.Prefix + Convert.ToBase64String(copy);
                Should.Throw<CryptographicException>(() => _sut.Decrypt(tampered));
            }
        }

        [Theory]
        [InlineData("enc:v1:!!!no-base64")]
        [InlineData("enc:v1:AAAA")]
        public void Decrypt_Of_Malformed_Value_Throws_CryptographicException(string value)
        {
            Should.Throw<CryptographicException>(() => _sut.Decrypt(value));
        }

        [Fact]
        public void Worst_Case_256_NonAscii_Chars_Fits_In_Column()
        {
            var input = new string('€', 256);
            _sut.Encrypt(input).Length.ShouldBeLessThanOrEqualTo(FieldEncryptionConsts.ColumnLength);
        }

        [Fact]
        public void Provider_Rejects_Reconfiguration_With_Another_Key()
        {
            FieldEncryptionProvider.Configure(new DeterministicAesFieldEncryptor(TestEncryption.Key)); // misma clave: inocuo
            var other = new DeterministicAesFieldEncryptor(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

            Should.Throw<InvalidOperationException>(() => FieldEncryptionProvider.Configure(other));
        }

        [Fact]
        public void Null_And_Empty_Pass_Through()
        {
            _sut.Encrypt(null).ShouldBeNull();
            _sut.Encrypt("").ShouldBe("");
            _sut.Decrypt(null).ShouldBeNull();
        }

        [Fact]
        public void Decrypt_Of_Legacy_Plain_Value_Returns_It_Unchanged()
        {
            _sut.Decrypt("legacy@plain.com").ShouldBe("legacy@plain.com");
        }

        [Fact]
        public void Other_Key_Produces_Different_Ciphertext()
        {
            var other = new DeterministicAesFieldEncryptor(Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)));

            other.Encrypt("secret@x.com").ShouldNotBe(_sut.Encrypt("secret@x.com"));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("<definir por variable de entorno>")]
        [InlineData("no-es-base64!!")]
        public void Invalid_Key_Fails_Without_Leaking_Value(string key)
        {
            var ex = Should.Throw<InvalidOperationException>(() => new DeterministicAesFieldEncryptor(key));
            ex.Message.ShouldContain("Encryption");
            if (!string.IsNullOrEmpty(key))
            {
                ex.Message.ShouldNotContain(key);
            }
        }

        [Fact]
        public void Key_With_Wrong_Length_Fails()
        {
            var shortKey = Convert.ToBase64String(new byte[16]);
            var ex = Should.Throw<InvalidOperationException>(() => new DeterministicAesFieldEncryptor(shortKey));
            ex.Message.ShouldContain("32 bytes");
            ex.Message.ShouldNotContain(shortKey);
        }

        [Fact]
        public void Converter_Encrypts_And_Decrypts()
        {
            var converter = new EncryptedStringConverter(_sut);

            var stored = (string)converter.ConvertToProvider("user@x.com");
            stored.ShouldStartWith(FieldEncryptionConsts.Prefix);
            converter.ConvertFromProvider(stored).ShouldBe("user@x.com");
        }
    }
}
