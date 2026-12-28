using System;

namespace BH;

internal sealed class Stop : Exception
{
	public Stop(string text)
		: base(text)
	{
	}

	public static void Require(bool ok, string text)
	{
		if (!ok)
		{
			throw new Stop(text);
		}
	}
}
