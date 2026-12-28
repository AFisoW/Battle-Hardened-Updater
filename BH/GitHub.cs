using System;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Runtime.Serialization;
using System.Text.RegularExpressions;

namespace BH;

internal static class GitHub
{
	private const string Api = "https://api.github.com/repos/sudravirodhin/easy-red-2-ai/releases/";

	public static Release Get(string tag = null)
	{
		Stop.Require(tag == null || Regex.IsMatch(tag, "\\Av\\d+\\.\\d+\\.\\d+\\z"), "Invalid release tag.");
		string text = "https://api.github.com/repos/sudravirodhin/easy-red-2-ai/releases/" + ((tag == null) ? "latest" : ("tags/" + tag));
		Log.Write("GET " + text);
		using HttpWebResponse httpWebResponse = Open(text, asset: false);
		using Stream input = httpWebResponse.GetResponseStream();
		using MemoryStream memoryStream = new MemoryStream();
		Download.Copy(input, memoryStream, 2097152L, null);
		memoryStream.Position = 0L;
		try
		{
			Release release = Release.Parse(memoryStream);
			Stop.Require(tag == null || release.tag_name == tag, "Unexpected release tag.");
			return release;
		}
		catch (SerializationException ex)
		{
			Log.Write(ex.ToString());
			throw new Stop("Invalid release metadata from GitHub.");
		}
	}

	public static HttpWebResponse Open(string url, bool asset)
	{
		Uri uri = new Uri(url);
		for (int i = 0; i < 5; i++)
		{
			Stop.Require(uri.Scheme == "https" && uri.IsDefaultPort && uri.UserInfo == "" && ((!asset) ? (uri.Host == "api.github.com") : (uri.Host == "github.com" || uri.Host == "release-assets.githubusercontent.com" || uri.Host == "objects.githubusercontent.com")), "Unexpected GitHub redirect. Download blocked.");
			HttpWebRequest httpWebRequest = (HttpWebRequest)WebRequest.Create(uri);
			httpWebRequest.Method = "GET";
			httpWebRequest.UserAgent = "GobbyLab-Battle-Hardened-Updater/1.0.0";
			httpWebRequest.Timeout = 20000;
			httpWebRequest.ReadWriteTimeout = 20000;
			httpWebRequest.AllowAutoRedirect = false;
			httpWebRequest.CachePolicy = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
			if (!asset)
			{
				httpWebRequest.Accept = "application/vnd.github+json";
			}
			HttpWebResponse httpWebResponse;
			try
			{
				httpWebResponse = (HttpWebResponse)httpWebRequest.GetResponse();
			}
			catch (WebException ex) when (ex.Response is HttpWebResponse)
			{
				using HttpWebResponse httpWebResponse2 = (HttpWebResponse)ex.Response;
				int statusCode = (int)httpWebResponse2.StatusCode;
				throw new Stop("GitHub returned HTTP " + statusCode + ((statusCode == 403 || statusCode == 429) ? ". Access denied or rate limit reached. Try later." : ". Check the release and try again."));
			}
			if (httpWebResponse.StatusCode == HttpStatusCode.OK)
			{
				return httpWebResponse;
			}
			using (httpWebResponse)
			{
				int statusCode2 = (int)httpWebResponse.StatusCode;
				Stop.Require(asset && (statusCode2 == 301 || statusCode2 == 302 || statusCode2 == 303 || statusCode2 == 307 || statusCode2 == 308) && !string.IsNullOrEmpty(httpWebResponse.Headers["Location"]), "Unexpected HTTP response " + statusCode2 + ".");
				uri = new Uri(uri, httpWebResponse.Headers["Location"]);
			}
		}
		throw new Stop("Too many download redirects.");
	}
}
