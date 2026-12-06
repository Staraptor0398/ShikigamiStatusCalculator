using SaveData.Serialization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace SaveData.Access
{
	public static class JsonDataAccess
	{
		public static void Save<T>(string path, T data)
		{
			string json = JsonSerializer.Write(data);
			byte[] bytes = new UTF8Encoding(false).GetBytes(json);

			string destinationPath = Path.GetFullPath(path);
			string directoryPath = Path.GetDirectoryName(destinationPath);
			string temporaryPath = Path.Combine(
				directoryPath,
				$".savedata-{Guid.NewGuid():N}.tmp");

			bool temporaryFileCreated = false;
			bool replacementStarted = false;

			try
			{
				using (var stream = new FileStream(
					temporaryPath,
					FileMode.CreateNew,
					FileAccess.Write,
					FileShare.None))
				{
					temporaryFileCreated = true;

					stream.Write(bytes, 0, bytes.Length);
					stream.Flush(true);
				}

				if (File.Exists(destinationPath))
				{
					replacementStarted = true;
					File.Replace(temporaryPath, destinationPath, null);
				}
				else
				{
					File.Move(temporaryPath, destinationPath);
				}
			}
			catch
			{
				// 置換失敗後に保存先が確認できない場合は、
				// 復旧に使用できるよう一時ファイルを残す。
				if (temporaryFileCreated &&
					(!replacementStarted || File.Exists(destinationPath)))
				{
					tryDeleteTemporaryFile(temporaryPath);
				}

				throw;
			}
		}

		public static T Load<T>(string path)
		{
			return Deserialize<T>(ReadText(path));
		}

		public static string ReadText(string path, Func<string, IDisposable> track = null)
		{
			using (track?.Invoke("SaveData.Json.ReadFile"))
			{
				return File.ReadAllText(path, Encoding.UTF8);
			}
		}

		public static int GetVersion(string json)
		{
			Dictionary<string, object> root = JsonParser.Parse(json) as Dictionary<string, object>;

			if (root == null)
			{
				throw new FormatException("Save data root must be an object.");
			}

			return root.TryGetValue("Version", out object value) ? (int)JsonObjectConverter.ConvertTo(value, typeof(int)) : 1;
		}

		public static T Deserialize<T>(string json, Func<string, IDisposable> track = null)
		{
			using (track?.Invoke("SaveData.Json.Deserialize"))
			{
				return (T)JsonObjectConverter.ConvertTo(JsonParser.Parse(json), typeof(T));
			}
		}

		private static void tryDeleteTemporaryFile(string path)
		{
			try
			{
				File.Delete(path);
			}
			catch (IOException)
			{
				// 保存失敗時の元の例外を維持する。
			}
			catch (UnauthorizedAccessException)
			{
				// 保存失敗時の元の例外を維持する。
			}
			catch (System.Security.SecurityException)
			{
				// 保存失敗時の元の例外を維持する。
			}
		}
	}
}
