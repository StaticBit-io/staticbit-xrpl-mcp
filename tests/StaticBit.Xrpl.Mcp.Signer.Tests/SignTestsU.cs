using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Extensions.Logging.Abstractions;
using StaticBit.Xrpl.Mcp.Signer.Audit;
using StaticBit.Xrpl.Mcp.Signer.Configuration;
using StaticBit.Xrpl.Mcp.Signer.Keystore;
using StaticBit.Xrpl.Mcp.Signer.Tools;
using Xrpl.Wallet;

namespace StaticBit.Xrpl.Mcp.Signer.Tests;

/// <summary>
/// End-to-end check that a wallet imported into the keystore produces a signed
/// transaction whose signature passes the SDK's own verification. Purely offline.
/// </summary>
[TestClass]
public class SignTestsU
{
    private string _tempDir = string.Empty;

    [TestInitialize]
    public void Setup()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "xrpl-signer-sign-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    [TestCleanup]
    public void Teardown()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
    }

    [TestMethod]
    public void TestU_RoundTrip_GeneratedWallet_SignAndVerify()
    {
        // 1. Generate a wallet via the SDK directly (this is what xrpl_wallet_generate does).
        XrplWallet wallet = XrplWallet.Generate("ed25519");
        Assert.IsNotNull(wallet.Seed);

        // 2. Persist via keystore.
        EncryptedFileKeystore keystore = new EncryptedFileKeystore(new SignerOptions
        {
            KeystorePath = Path.Combine(_tempDir, "ks.json"),
            Passphrase = "test-passphrase",
        });
        keystore.Add("test", wallet.Seed!, wallet.ClassicAddress, wallet.PublicKey, "ed25519");

        // 3. Load seed back and re-derive wallet (this is what xrpl_sign does).
        string restoredSeed = keystore.GetSeed("test");
        XrplWallet restored = XrplWallet.FromSeed(restoredSeed, masterAddress: null, algorithm: "ed25519");

        Assert.AreEqual(wallet.ClassicAddress, restored.ClassicAddress, "Address must survive keystore round-trip.");
        Assert.AreEqual(wallet.PublicKey, restored.PublicKey, "Public key must survive keystore round-trip.");

        // 4. Sign a minimal Payment transaction.
        Dictionary<string, object> tx = new Dictionary<string, object>
        {
            ["TransactionType"] = "Payment",
            ["Account"] = wallet.ClassicAddress,
            ["Destination"] = wallet.ClassicAddress,
            ["Amount"] = "1000000",
            ["Fee"] = "12",
            ["Sequence"] = 1u,
            ["LastLedgerSequence"] = 100u,
            ["SigningPubKey"] = wallet.PublicKey,
        };
        SignatureResult signed = restored.Sign(tx);

        Assert.IsFalse(string.IsNullOrEmpty(signed.TxBlob), "Signed blob must not be empty.");
        Assert.IsFalse(string.IsNullOrEmpty(signed.Hash), "Transaction hash must be populated.");

        // 5. Verify the signature with the SDK's verifier.
        Assert.IsTrue(global::Xrpl.Wallet.Signer.VerifySignature(signed.TxBlob),
            "SDK signature verifier must accept the produced blob.");
    }

    [TestMethod]
    public void TestU_RoundTrip_FromSeed_Import()
    {
        // Pre-existing seed flow (xrpl_wallet_import_seed).
        XrplWallet original = XrplWallet.Generate("ed25519");
        string seed = original.Seed!;

        EncryptedFileKeystore keystore = new EncryptedFileKeystore(new SignerOptions
        {
            KeystorePath = Path.Combine(_tempDir, "ks.json"),
            Passphrase = "pw",
        });
        keystore.Add("imported", seed, original.ClassicAddress, original.PublicKey, "ed25519");

        Assert.AreEqual(seed, keystore.GetSeed("imported"));
    }

    [TestMethod]
    [DataRow("ed25519", "secp256k1")]
    [DataRow("secp256k1", "ed25519")]
    public void TestU_Sign_KeepsTheAddressOfAnEntryImportedWithAMismatchedAlgorithm(string curve, string recorded)
    {
        // An SDK before 11.20 ignored the requested algorithm: the entry holds the address of the seed's own curve.
        XrplWallet original = XrplWallet.Generate(curve);
        EncryptedFileKeystore keystore = NewKeystore();
        keystore.Add("old", original.Seed!, original.ClassicAddress, original.PublicKey, recorded);

        XrplWallet restored = SignTools.RestoreSeedWallet(keystore.GetSeed("old"), keystore.GetMetadata("old")!);

        Assert.AreEqual(original.ClassicAddress, restored.ClassicAddress);
        Assert.AreEqual(original.PublicKey, restored.PublicKey);
    }

    [TestMethod]
    [DataRow("ed25519", "secp256k1")]
    [DataRow("secp256k1", "ed25519")]
    public void TestU_ImportSeed_WithAnOverride_SignsForTheImportedAddress(string curve, string algorithm)
    {
        string seed = XrplWallet.Generate(curve).Seed!;
        EncryptedFileKeystore keystore = NewKeystore();
        new WalletTools(keystore).ImportSeed("override", seed, algorithm);
        WalletMetadata meta = keystore.GetMetadata("override")!;

        XrplWallet restored = SignTools.RestoreSeedWallet(seed, meta);

        Assert.AreEqual(meta.Address, restored.ClassicAddress);
        Assert.AreNotEqual(XrplWallet.FromSeed(seed).ClassicAddress, restored.ClassicAddress);
    }

    [TestMethod]
    public void TestU_ImportSeed_NormalizesTheAlgorithm_AndRefusesAnUnknownOne()
    {
        XrplWallet original = XrplWallet.Generate("ed25519");
        EncryptedFileKeystore keystore = NewKeystore();
        WalletTools tool = new WalletTools(keystore);

        tool.ImportSeed("upper", original.Seed!, " ED25519 ");

        Assert.AreEqual(original.ClassicAddress, keystore.GetMetadata("upper")!.Address);
        Assert.ThrowsExactly<ArgumentException>(() => tool.ImportSeed("typo", original.Seed!, "ed25518"));
        Assert.IsFalse(keystore.Exists("typo"));
    }

    [TestMethod]
    public void TestU_Sign_RefusesASeedThatDoesNotGiveTheRecordedKey()
    {
        XrplWallet original = XrplWallet.Generate("ed25519");
        WalletMetadata meta = new WalletMetadata("bad", original.ClassicAddress, original.PublicKey, "ed25519", "");

        Assert.ThrowsExactly<InvalidOperationException>(
            () => SignTools.RestoreSeedWallet(XrplWallet.Generate("ed25519").Seed!, meta));
    }

    [TestMethod]
    public void TestU_Sign_AuditsARefusalToRestoreTheWallet()
    {
        XrplWallet recorded = XrplWallet.Generate("ed25519");
        EncryptedFileKeystore keystore = NewKeystore();
        keystore.Add("bad", XrplWallet.Generate("ed25519").Seed!, recorded.ClassicAddress, recorded.PublicKey, "ed25519");
        string logPath = Path.Combine(_tempDir, "audit.jsonl");
        SignTools tool = new SignTools(keystore, new FileAuditLogger(logPath, NullLogger<FileAuditLogger>.Instance));

        Assert.ThrowsExactly<InvalidOperationException>(() => tool.Sign("bad", "{\"TransactionType\":\"AccountSet\"}"));

        StringAssert.Contains(File.ReadAllText(logPath), "Refusing to sign");
    }

    private EncryptedFileKeystore NewKeystore() => new EncryptedFileKeystore(new SignerOptions
    {
        KeystorePath = Path.Combine(_tempDir, "ks.json"),
        Passphrase = "test-passphrase",
    });
}
