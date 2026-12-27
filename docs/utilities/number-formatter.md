# NumberFormatter

<xref:Espale.Utilities.NumberFormatter> shortens big numbers for the UI. The result is the same on every system language, and it's cut instead of rounded, so a price never looks affordable a moment too early.

```csharp
using Espale.Utilities;

NumberFormatter.Format(999);         // "999"
NumberFormatter.Format(1234);        // "1.2K"
NumberFormatter.Format(45678);       // "45.6K"
NumberFormatter.Format(123456);      // "123K"
NumberFormatter.Format(4560000);     // "4.5M"

NumberFormatter.Format(6.5);         // "6"
NumberFormatter.Format(6.5, 1);      // "6.5", keeps up to 1 decimal below 1000

NumberFormatter.FormatSigned(12.5);  // "+12.5"
NumberFormatter.FormatSigned(-3);    // "-3"
```

The suffixes are K, M, B, T, Qa, Qi, Sx, Sp, Oc, No and Dc (10³³). Bigger numbers use scientific notation, such as `1.5e+36`.
