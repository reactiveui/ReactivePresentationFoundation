// Copyright (c) 2019-2026 Chris Pulman and contributors. MIT licensed.
import java.io.File;
import java.nio.file.Files;
import java.nio.file.Path;
import java.security.*;
import java.security.cert.X509Certificate;
import java.util.*;
import org.jetbrains.zip.signer.signer.PublicKeyUtils;
import org.jetbrains.zip.signer.signing.DefaultSignatureProvider;
import org.jetbrains.zip.signer.signing.ZipSigner;
import org.jetbrains.zip.signer.verifier.*;
import thirdparty.bouncycastle.cert.jcajce.JcaCertStore;
import thirdparty.bouncycastle.cms.*;
import thirdparty.bouncycastle.cms.jcajce.*;
import thirdparty.bouncycastle.operator.jcajce.*;

/** Native JetBrains ZIP and VSCE CMS author signing with a non-exportable PKCS11 key. */
class PluginSigner {
    public static void main(String[] args) throws Exception {
        String operation = args[0];
        if (operation.equals("self-test-sign")) {
            // No production credentials: an ephemeral key exercises both native signature formats.
            var keyPairGenerator = KeyPairGenerator.getInstance("RSA");
            keyPairGenerator.initialize(2048);
            var pair = keyPairGenerator.generateKeyPair();
            var name = new thirdparty.bouncycastle.asn1.x500.X500Name("CN=RPF signing runtime fixture");
            var builder = new thirdparty.bouncycastle.cert.jcajce.JcaX509v3CertificateBuilder(
                name, java.math.BigInteger.ONE, new Date(System.currentTimeMillis() - 60000), new Date(System.currentTimeMillis() + 86400000), name, pair.getPublic());
            var certificate = new thirdparty.bouncycastle.cert.jcajce.JcaX509CertificateConverter().getCertificate(
                builder.build(new JcaContentSignerBuilder("SHA256withRSA").build(pair.getPrivate())));
            var chain = List.of(certificate);
            Files.writeString(Path.of(args[5]), pem(certificate));
            signCms(args[1], args[2], pair.getPrivate(), chain, null);
            ZipSigner.sign(new File(args[3]), new File(args[4]), chain,
                new DefaultSignatureProvider(PublicKeyUtils.INSTANCE.getSuggestedSignatureAlgorithm(pair.getPublic()), pair.getPrivate()));
            return;
        }
        String fingerprint = System.getenv("CERTUM_CERT_FINGERPRINT").replace(":", "").replace(" ", "").toUpperCase(Locale.ROOT);
        if (!fingerprint.matches("[0-9A-F]{64}")) throw new IllegalArgumentException("Expected SHA256 author fingerprint");
        if (operation.equals("verify-zip")) {
            var result = ZipVerifier.verify(new File(args[1]));
            X509Certificate certificate = readCertificate(args[2], fingerprint);
            if (!(result instanceof SuccessfulVerificationResult success) || !success.isSignedBy(certificate))
                throw new SignatureException("JetBrains archive signature does not match expected author");
            return;
        }
        if (operation.equals("verify-cms")) {
            X509Certificate certificate = readCertificate(args[3], fingerprint);
            var cms = new CMSSignedData(new CMSProcessableByteArray(Files.readAllBytes(Path.of(args[1]))), Files.readAllBytes(Path.of(args[2])));
            var signers = cms.getSignerInfos().getSigners();
            if (signers.size() != 1 || !signers.iterator().next().verify(new JcaSimpleSignerInfoVerifierBuilder().build(certificate)))
                throw new SignatureException("VSCE manifest CMS signature does not match expected author");
            return;
        }
        Provider provider = Security.getProvider("SunPKCS11").configure(args[3]);
        Security.addProvider(provider);
        KeyStore store = KeyStore.getInstance("PKCS11", provider);
        // PKCS11 is a token, not a file. The upstream ZIP signer CLI opens a file here.
        store.load(null, new char[0]);
        String alias = null;
        for (var names = store.aliases(); names.hasMoreElements();) {
            String candidate = names.nextElement();
            if (store.isKeyEntry(candidate) && store.getCertificate(candidate) instanceof X509Certificate certificate && hash(certificate).equals(fingerprint)) {
                if (alias != null) throw new KeyStoreException("Ambiguous author key");
                alias = candidate;
            }
        }
        if (alias == null) throw new KeyStoreException("Expected author key is absent from PKCS11 token");
        var key = (PrivateKey)store.getKey(alias, new char[0]);
        var chain = Arrays.stream(store.getCertificateChain(alias)).map(c -> (X509Certificate)c).toList();
        if (chain.isEmpty()) throw new KeyStoreException("Author certificate chain is missing");
        for (var certificate : chain) certificate.checkValidity();
        Files.writeString(Path.of(args[4]), pem(chain.get(0)));
        if (operation.equals("sign-zip")) {
            ZipSigner.sign(new File(args[1]), new File(args[2]), chain,
                new DefaultSignatureProvider(PublicKeyUtils.INSTANCE.getSuggestedSignatureAlgorithm(chain.get(0).getPublicKey()), key));
        } else if (operation.equals("sign-cms")) {
            signCms(args[1], args[2], key, chain, provider);
        } else throw new IllegalArgumentException("Unknown signing operation");
    }
    private static void signCms(String input, String output, PrivateKey key, List<X509Certificate> chain, Provider provider) throws Exception {
        var generator = new CMSSignedDataGenerator();
        var signerBuilder = new JcaContentSignerBuilder("SHA256withRSA");
        if (provider != null) signerBuilder.setProvider(provider);
        var signer = signerBuilder.build(key);
        generator.addSignerInfoGenerator(new JcaSignerInfoGeneratorBuilder(new JcaDigestCalculatorProviderBuilder().build()).build(signer, chain.get(0)));
        generator.addCertificates(new JcaCertStore(chain));
        Files.write(Path.of(output), generator.generate(new CMSProcessableByteArray(Files.readAllBytes(Path.of(input))), false).getEncoded());
    }
    private static String hash(X509Certificate certificate) throws Exception {
        return HexFormat.of().withUpperCase().formatHex(MessageDigest.getInstance("SHA-256").digest(certificate.getEncoded()));
    }
    private static String pem(X509Certificate certificate) throws Exception {
        return "-----BEGIN CERTIFICATE-----\n" + Base64.getMimeEncoder(64, new byte[]{10}).encodeToString(certificate.getEncoded()) + "\n-----END CERTIFICATE-----\n";
    }
    private static X509Certificate readCertificate(String path, String fingerprint) throws Exception {
        try (var input = Files.newInputStream(Path.of(path))) {
            var certificate = (X509Certificate)java.security.cert.CertificateFactory.getInstance("X.509").generateCertificate(input);
            if (!hash(certificate).equals(fingerprint)) throw new SignatureException("Author fingerprint mismatch");
            certificate.checkValidity();
            return certificate;
        }
    }
}
