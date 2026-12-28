using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text.RegularExpressions;

namespace BH;

[DataContract]
internal sealed class Release
{
	public Version Version;

	public Asset Zip;

	public string Expected;

	internal const string Repo = "sudravirodhin/easy-red-2-ai";

	[DataMember(IsRequired = true)]
	public string tag_name { get; set; }

	[DataMember(IsRequired = true)]
	public bool prerelease { get; set; }

	[DataMember(IsRequired = true)]
	public bool draft { get; set; }

	[DataMember(IsRequired = true)]
	public Asset[] assets { get; set; }

	public static Release Parse(Stream s)
	{
		Release release = (Release)new DataContractJsonSerializer(typeof(Release)).ReadObject(s);
		Stop.Require(release != null && !release.draft && !release.prerelease && Regex.IsMatch(release.tag_name ?? "", "\\Av[0-9]+\\.[0-9]+\\.[0-9]+\\z") && Version.TryParse(release.tag_name.Substring(1), out release.Version), "No valid stable GitHub release was found.");
		string name = "EasyRed2HumanAI-" + release.tag_name + "-Plugin-Only.zip";
		List<Asset> list = (release.assets ?? Array.Empty<Asset>()).Where((Asset a) => a != null && string.Equals(a.name, name, StringComparison.OrdinalIgnoreCase)).ToList();
		Stop.Require(list.Count == 1, "Expected exactly one official Plugin-Only ZIP for this release.");
		Asset asset = (release.Zip = list[0]);
		Stop.Require(asset.name == name && asset.state == "uploaded" && asset.browser_download_url == "https://github.com/sudravirodhin/easy-red-2-ai/releases/download/" + release.tag_name + "/" + name, "Unexpected release filename, state or download URL.");
		Stop.Require(asset.size > 0 && asset.size <= 67108864, "Invalid or oversized release archive.");
		Stop.Require(Regex.IsMatch(asset.digest ?? "", "\\Asha256:[0-9a-fA-F]{64}\\z"), "GitHub did not provide a complete SHA-256 digest. Installation blocked.");
		release.Expected = asset.digest.Substring(7).ToLowerInvariant();
		Log.Write("Release " + release.tag_name + " " + name + " bytes=" + asset.size + " expected SHA-256=" + release.Expected);
		return release;
	}
}
