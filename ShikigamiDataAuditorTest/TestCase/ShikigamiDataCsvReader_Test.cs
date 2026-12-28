using ShikigamiDataAuditor.Access;
using ShikigamiDataAuditor.Model;
using System.Text;

namespace ShikigamiDataAuditorTest.TestCase
{
	[TestClass]
	public class ShikigamiDataCsvReader_Test
	{
		[TestMethod]
		public void ReadValidCsv()
		{
			string filePath = Path.GetTempFileName();
			try
			{
				File.WriteAllText(filePath,
					"レア度,式神名,攻撃力,HP,防御力,素早さ,会心率,会心DMG,効果命中,効果抵抗\n" +
					"SSR,不見岳,2492,12532,538,115,8,130,0,0\n",
					Encoding.UTF8);

				IReadOnlyList<ShikigamiStatus> actual = new ShikigamiDataCsvReader().Read(filePath);

				Assert.AreEqual(1, actual.Count);
				Assert.AreEqual(130, actual[0].Values[StatType.CRITICAL_DAMAGE]);
			}
			finally
			{
				File.Delete(filePath);
			}
		}
	}
}
