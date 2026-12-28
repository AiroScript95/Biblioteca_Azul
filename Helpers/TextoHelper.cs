using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace KyoneMusic.Helpers
{
    public class TextHelper
    {
        public static string String_Format(string chave, params object[] termos)
        {
            return string.Format((string)Application.Current.FindResource(chave), termos);
        }

        public static string Normalize_Text(string? texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return "";
            return texto.Trim('\u200B', '\uFEFF').Normalize(NormalizationForm.FormC);
        }
    }
}