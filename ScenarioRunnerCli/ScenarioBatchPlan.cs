using System.Collections.Generic;
using System.Runtime.Serialization;

namespace ScenarioRunnerCli
{
	[DataContract]
	internal sealed class ScenarioBatchPlan
	{
		internal const int SCHEMA_VERSION = 1;

		[DataMember(Name = "SchemaVersion", Order = 1)]
		public int SchemaVersion { get; set; }

		[DataMember(Name = "ExpectedScenarioCount", Order = 2)]
		public int ExpectedScenarioCount { get; set; }

		[DataMember(Name = "Scenarios", Order = 3)]
		public List<ScenarioBatchPlanScenario> Scenarios { get; set; }
	}

	[DataContract]
	internal sealed class ScenarioBatchPlanScenario
	{
		[DataMember(Name = "Sequence", Order = 1)]
		public int Sequence { get; set; }

		[DataMember(Name = "RelativePath", Order = 2)]
		public string RelativePath { get; set; }
	}
}
