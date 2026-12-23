using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace CeeFind
{
	public class SearchResult
	{
		internal SimpleMatchCollection Collection
		{
			get;
			set;
		}

		internal FileInfo File
		{
			get;
			set;
		}

		internal string Line
		{
			get;
			set;
		}

		/// <summary>Counted from 1. Not set when the file is read as a single string.</summary>
		internal int LineNumber
		{
			get;
			init;
		}

		public SearchResult(SimpleMatchCollection collection, string line, FileInfo file)
		{
			this.Collection = collection;
			this.Line = line;
			this.File = file;
		}
	}
}