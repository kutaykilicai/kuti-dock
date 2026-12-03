namespace KutiDock.Core;

public sealed record SearchHit(string Name, string Folder, bool IsFolder)
{
	public string FullPath
	{
		get
		{
			if (Folder.Length != 0)
			{
				return Folder.TrimEnd('\\') + "\\" + Name;
			}
			return Name;
		}
	}
}
