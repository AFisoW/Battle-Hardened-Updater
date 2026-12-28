using System;
using System.IO;

namespace BH;

internal sealed class Installed
{
	public readonly string Root;

	public readonly string PathName;

	public readonly string Hash;

	public readonly Version Version;

	public Installed(string root)
	{
		Root = root;
		PathName = Game.Locate(root);
		using (FileStream s = File.OpenRead(PathName))
		{
			Version = Game.Read(PathName);
			Hash = Integrity.Hash(s);
		}
		Log.Write("Installed DLL SHA-256=" + Hash);
	}
}
