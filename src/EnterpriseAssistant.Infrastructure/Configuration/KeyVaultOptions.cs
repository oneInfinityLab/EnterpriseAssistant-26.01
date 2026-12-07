namespace EnterpriseAssistant.Infrastructure.Configuration;

using System;

/// <summary>
/// Configuration options and URI validator for Azure Key Vault secret loading.
/// </summary>
public sealed class KeyVaultOptions
{
    public string VaultUri { get; init; } = string.Empty;

    public static bool TryValidateVaultUri(string? vaultUri, out Uri? validatedUri)
    {
        validatedUri = null;
        if (string.IsNullOrWhiteSpace(vaultUri))
        {
            return false;
        }

        if (!Uri.TryCreate(vaultUri.Trim(), UriKind.Absolute, out var parsed) ||
            !parsed.Scheme.Equals(Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "KeyVault:VaultUri must be a valid absolute HTTPS URI (e.g., https://<vault-name>.vault.azure.net/).");
        }

        validatedUri = parsed;
        return true;
    }
}
