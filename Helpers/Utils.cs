using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace biblioteca.Helpers
{
    public class Utils
    {
        public static int Percent(int value, int total)
        {
            return total == 0  ? 0 : value * 100 / total;
        }

    }
}
