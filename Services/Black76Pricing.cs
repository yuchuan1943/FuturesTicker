namespace FuturesTicker.Services;

/// <summary>
/// 期货期权 Black-76 定价模型 + 历史波动率估算。
/// 用于给期权详情窗口提供参考理论价（估算值，非行情源官方值）。
/// </summary>
public static class Black76Pricing
{
    /// <summary>无风险利率（年化），固定假设。</summary>
    public const double RiskFreeRate = 0.02;

    /// <summary>历史波动率年化系数（近似每年交易日数）。</summary>
    private const double AnnualizationFactor = 252.0;

    /// <summary>Black-76 期货期权理论价。isCall=true 看涨，false 看跌。</summary>
    /// <param name="F">标的期货当前价。</param>
    /// <param name="K">行权价。</param>
    /// <param name="T">剩余时间（年）。</param>
    /// <param name="r">无风险利率（年化）。</param>
    /// <param name="sigma">波动率（年化）。</param>
    public static double Price(bool isCall, double F, double K, double T, double r, double sigma)
    {
        if (T <= 0 || sigma <= 0 || F <= 0 || K <= 0) return 0;

        double sqT = Math.Sqrt(T);
        double d1 = (Math.Log(F / K) + 0.5 * sigma * sigma * T) / (sigma * sqT);
        double d2 = d1 - sigma * sqT;

        double disc = Math.Exp(-r * T);
        if (isCall)
            return disc * (F * NormalCdf(d1) - K * NormalCdf(d2));
        return disc * (K * NormalCdf(-d2) - F * NormalCdf(-d1));
    }

    /// <summary>从日K收盘价序列估算年化历史波动率（对数收益率标准差）。</summary>
    public static double HistoricalVolatility(IReadOnlyList<double> closes)
    {
        if (closes == null || closes.Count < 3) return 0;

        var rets = new List<double>();
        for (int i = 1; i < closes.Count; i++)
        {
            double prev = closes[i - 1];
            double cur = closes[i];
            if (prev <= 0 || cur <= 0) continue;
            rets.Add(Math.Log(cur / prev));
        }
        if (rets.Count < 2) return 0;

        double mean = rets.Average();
        double sumSq = 0;
        foreach (var r in rets) sumSq += (r - mean) * (r - mean);
        double dailyStd = Math.Sqrt(sumSq / (rets.Count - 1)); // 样本标准差
        return dailyStd * Math.Sqrt(AnnualizationFactor);
    }

    /// <summary>根据期权月份（如 "2612"）估算剩余时间（年）。到期日近似为标的交割月前一个月的月末。</summary>
    public static double TimeToExpiry(string month, DateTime now)
    {
        if (month.Length != 4) return 0;
        if (!int.TryParse(month[..2], out int yy) || !int.TryParse(month[2..], out int mm)) return 0;
        if (mm is < 1 or > 12) return 0;

        int year = yy + 2000;
        // 期权到期 ≈ 标的交割月（year-mm）前一个月的最后一天。
        var firstOfTargetMonth = new DateTime(year, mm, 1);
        var expire = firstOfTargetMonth.AddDays(-1); // 前一个月月末

        if (expire <= now) return 0;
        return (expire - now).TotalDays / 365.0;
    }

    /// <summary>标准正态分布累积分布函数 N(x)。</summary>
    private static double NormalCdf(double x) => 0.5 * (1.0 + Erf(x / Math.Sqrt(2.0)));

    /// <summary>误差函数 erf(x)，Abramowitz &amp; Stegun 7.1.26 近似（误差 &lt; 1.5e-7）。</summary>
    private static double Erf(double x)
    {
        double sign = x < 0 ? -1 : 1;
        x = Math.Abs(x);

        const double a1 = 0.254829592;
        const double a2 = -0.284496736;
        const double a3 = 1.421413741;
        const double a4 = -1.453152027;
        const double a5 = 1.061405429;
        const double p = 0.3275911;

        double t = 1.0 / (1.0 + p * x);
        double y = 1.0 - (((((a5 * t + a4) * t) + a3) * t + a2) * t + a1) * t * Math.Exp(-x * x);
        return sign * y;
    }
}
