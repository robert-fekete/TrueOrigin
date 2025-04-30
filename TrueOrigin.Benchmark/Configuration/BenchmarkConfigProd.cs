using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrueOrigin.Benchmark.Configuration
{
    internal class BenchmarkConfigProd : IBenchmarkConfig
    {
        public string SsdBusFolder { get; set; } = "/app/true_origin/data/test_bus";
        public string HddBusFolder { get; set; } = "/data/storage2/app/test_bus";
    }
}
