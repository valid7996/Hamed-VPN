/*
 * HamedVPNs - A GUI VPN client that fetches, tests and load-balances multiple xray configs suited for your network.
 * Copyright (C) 2026 RichTiTAN (original author, CrimsonX)
 * Modified (C) 2026 HAJMETI (hamedvpns)
 *
 * This program is free software: you can redistribute it and/or modify
 * it under the terms of the GNU General Public License as published by
 * the Free Software Foundation, either version 3 of the License, or
 * (at your option) any later version.
 *
 * This program is distributed in the hope that it will be useful,
 * but WITHOUT ANY WARRANTY; without even the implied warranty of
 * MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
 * GNU General Public License for more details.
 *
 * You should have received a copy of the GNU General Public License
 * along with this program.  If not, see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace HamedVPNs.Services
{
    /// <summary>
    /// Public configuration feeds used when no private worker endpoints are configured
    /// (AppSecrets.WorkerUrls empty) or when all workers fail. Sources are live public
    /// aggregator subscriptions; entries are deduplicated and, for the country exit
    /// feed, their remarks are normalized to the "CC|label" form the feed parser expects.
    /// Each pool is listed on two CDNs (jsDelivr first, then raw.githubusercontent)
    /// so at least one mirror is usually reachable.
    /// </summary>
    public static class PublicSources
    {
        private static readonly HttpClient Client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

        private static readonly string[] FeedUrls = new string[]
        {
            "https://cdn.jsdelivr.net/gh/mahdibland/V2RayAggregator@master/sub/sub_merge.txt",
            "https://raw.githubusercontent.com/mahdibland/V2RayAggregator/master/sub/sub_merge.txt",
            "https://cdn.jsdelivr.net/gh/ermaozi/get_subscribe@main/subscribe/v2ray.txt",
            "https://raw.githubusercontent.com/ermaozi/get_subscribe/main/subscribe/v2ray.txt",
        };

        private static readonly TimeSpan CacheLifetime = TimeSpan.FromHours(1);

        private static readonly object Gate = new object();
        private static List<string>? _cachedLinks;
        private static string? _cachedCountryText;
        private static DateTime _cachedUtc = DateTime.MinValue;

        // ISO 3166-1 alpha-2 codes commonly seen in public feed remarks.
        private static readonly HashSet<string> CountryCodes = new HashSet<string>(StringComparer.Ordinal)
        {
            "US", "CA", "GB", "DE", "FR", "NL", "BE", "LU", "AT", "CH", "IE", "ES", "PT", "IT",
            "SE", "NO", "DK", "FI", "IS", "PL", "CZ", "SK", "HU", "RO", "BG", "GR", "TR", "UA",
            "RU", "LT", "LV", "EE", "MD", "RS", "HR", "SI", "BA", "MK", "AL", "ME", "GE", "AM",
            "AZ", "IL", "AE", "SA", "QA", "KW", "BH", "OM", "JO", "LB", "IN", "PK", "SG", "JP",
            "KR", "HK", "TW", "VN", "TH", "MY", "ID", "PH", "AU", "NZ", "BR", "AR", "CL", "MX",
            "ZA", "NG", "KE", "KZ", "UZ",
        };

        private static readonly Dictionary<string, string> CountryNames = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["United States"] = "US", ["Germany"] = "DE", ["Netherlands"] = "NL",
            ["United Kingdom"] = "GB", ["England"] = "GB", ["France"] = "FR",
            ["Turkey"] = "TR", ["Finland"] = "FI", ["Sweden"] = "SE", ["Canada"] = "CA",
            ["Switzerland"] = "CH", ["Austria"] = "AT", ["Italy"] = "IT", ["Spain"] = "ES",
            ["Poland"] = "PL", ["Czech"] = "CZ", ["Romania"] = "RO", ["Russia"] = "RU",
            ["Ukraine"] = "UA", ["Japan"] = "JP", ["Korea"] = "KR", ["Singapore"] = "SG",
            ["Hong Kong"] = "HK", ["Taiwan"] = "TW", ["Australia"] = "AU", ["Brazil"] = "BR",
            ["India"] = "IN", ["UAE"] = "AE", ["Dubai"] = "AE", ["Israel"] = "IL",
            ["Malaysia"] = "MY", ["Indonesia"] = "ID", ["Vietnam"] = "VN", ["Thailand"] = "TH",
            ["Mexico"] = "MX", ["Argentina"] = "AR", ["Norway"] = "NO", ["Denmark"] = "DK",
            ["Belgium"] = "BE", ["Ireland"] = "IE",
        };

        /// <summary>Deduplicated public config links (vless/trojan only, per the parser).</summary>
        public static async Task<List<string>> GetLinksAsync(CancellationToken ct)
        {
            List<string>? cached = _cachedLinks;
            if (cached != null && DateTime.UtcNow - _cachedUtc < CacheLifetime) return cached;
            var seen = new HashSet<string>(StringComparer.Ordinal);
            var merged = new List<string>();
            foreach (string url in FeedUrls)
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    string content = await FetchAsync(url, ct).ConfigureAwait(false);
                    foreach (string link in XrayLinkParser.ExtractConfigs(content))
                    {
                        string identity = XrayLinkParser.ConfigIdentity(link);
                        if (identity.Length == 0) identity = link.Trim();
                        if (seen.Add(identity)) merged.Add(link);
                    }
                    if (merged.Count >= 200) break;
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex)
                {
                    SimpleLogger.Log($"[PublicSources] {url} failed: {ex.Message}");
                }
            }
            if (merged.Count > 0)
            {
                lock (Gate)
                {
                    _cachedLinks = merged;
                    _cachedUtc = DateTime.UtcNow;
                    _cachedCountryText = null;
                }
            }
            return merged;
        }

        /// <summary>
        /// Feed text whose remarks are rewritten as "CC|label" so CountryExitFeed.Parse
        /// can derive one exit node per country from the public links.
        /// </summary>
        public static async Task<string> GetCountryFeedTextAsync(CancellationToken ct)
        {
            lock (Gate)
            {
                if (_cachedCountryText != null && DateTime.UtcNow - _cachedUtc < CacheLifetime)
                    return _cachedCountryText;
            }
            var links = await GetLinksAsync(ct).ConfigureAwait(false);
            var tagged = new List<string>();
            foreach (string link in links)
            {
                string code = CountryCodeFor(link);
                if (code.Length == 2) tagged.Add(RewriteFragment(link, code));
            }
            string text = string.Join("\n", tagged);
            if (text.Length > 0)
            {
                lock (Gate) { _cachedCountryText = text; }
            }
            return text;
        }

        public static string CountryCodeFor(string link)
        {
            int hash = link.IndexOf('#');
            if (hash < 0) return "";
            string fragment = link.Substring(hash + 1);
            string decoded = fragment;
            try { decoded = Uri.UnescapeDataString(fragment); }
            catch { /* keep raw fragment */ }
            string code = CodeFromRemark(decoded);
            if (code.Length == 2) return code;
            return CodeFromRemark(fragment);
        }

        private static string RewriteFragment(string link, string code)
        {
            int hash = link.IndexOf('#');
            string remark = hash >= 0 ? link.Substring(hash + 1) : "";
            try { remark = Uri.UnescapeDataString(remark); }
            catch { /* keep raw remark */ }
            if (remark.Length == 0) remark = code;
            return link.Substring(0, hash >= 0 ? hash : link.Length) + "#" + code + "|" + remark;
        }

        private static string CodeFromRemark(string remark)
        {
            if (string.IsNullOrEmpty(remark)) return "";
            // 1) Regional-indicator (flag) emoji pair → ISO code.
            for (int i = 0; i + 1 < remark.Length; i++)
            {
                if (!char.IsSurrogatePair(remark, i)) continue;
                int cp = char.ConvertToUtf32(remark, i);
                if (cp < 0x1F1E6 || cp > 0x1F1FF) continue;
                int next = i + 2;
                if (next + 1 < remark.Length && char.IsSurrogatePair(remark, next))
                {
                    int cp2 = char.ConvertToUtf32(remark, next);
                    if (cp2 >= 0x1F1E6 && cp2 <= 0x1F1FF)
                        return new string(new[] { (char)('A' + (cp - 0x1F1E6)), (char)('A' + (cp2 - 0x1F1E6)) });
                }
            }
            // 2) Standalone two-letter token that is a known ISO code ("UK" → "GB").
            foreach (Match m in Regex.Matches(remark.ToUpperInvariant(), "(?<![A-Z])([A-Z]{2})(?![A-Z])"))
            {
                string token = m.Groups[1].Value;
                if (token == "UK") token = "GB";
                if (CountryCodes.Contains(token)) return token;
            }
            // 3) Full country names for feeds that spell them out.
            foreach (var kv in CountryNames)
            {
                if (remark.IndexOf(kv.Key, StringComparison.OrdinalIgnoreCase) >= 0) return kv.Value;
            }
            return "";
        }

        private static async Task<string> FetchAsync(string url, CancellationToken ct)
        {
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.UserAgent.ParseAdd("HamedVPNs-App/1.0");
            using var resp = await Client.SendAsync(req, ct).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return "";
            return await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        }
    }
}
