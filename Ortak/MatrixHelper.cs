namespace GoruntuIslemeProjesi.Ortak;

/// <summary>
/// Saf C# matris işlemleri: Kısmi pivotlamalı Gauss-Jordan NxN matris tersi ve matris-vektör çarpımı.
/// </summary>
public static class MatrixHelper
{
    /// <summary>
    /// Gauss-Jordan yok etme yöntemi ve kısmi pivotlama (satır takası) ile NxN kare matrisin tersini alır.
    /// Matris tekilse (tersi yoksa) null döner.
    /// </summary>
    public static double[,]? MatrisTersiniAl(double[,] matris)
    {
        int n = matris.GetLength(0);
        if (n != matris.GetLength(1))
        {
            throw new ArgumentException("Matris kare olmalıdır (N×N).", nameof(matris));
        }

        var a = new double[n, n];
        var inv = new double[n, n];

        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++)
            {
                a[i, j] = matris[i, j];
                inv[i, j] = (i == j) ? 1.0 : 0.0;
            }
        }

        const double epsilon = 1e-12;

        for (int col = 0; col < n; col++)
        {
            // Kısmi pivotlama: mevcut sütunda mutlak değeri en büyük pivot satırını bul
            int pivotRow = col;
            double maxAbs = Math.Abs(a[col, col]);
            for (int row = col + 1; row < n; row++)
            {
                double val = Math.Abs(a[row, col]);
                if (val > maxAbs)
                {
                    maxAbs = val;
                    pivotRow = row;
                }
            }

            if (maxAbs < epsilon)
            {
                return null; // Tekil (singular) matris
            }

            // Gerekirse satır takası yap
            if (pivotRow != col)
            {
                for (int k = 0; k < n; k++)
                {
                    (a[col, k], a[pivotRow, k]) = (a[pivotRow, k], a[col, k]);
                    (inv[col, k], inv[pivotRow, k]) = (inv[pivotRow, k], inv[col, k]);
                }
            }

            // Pivot satırını 1'e normalize et
            double pivot = a[col, col];
            for (int k = 0; k < n; k++)
            {
                a[col, k] /= pivot;
                inv[col, k] /= pivot;
            }

            // Diğer tüm satırlarda bu sütunu sıfırla
            for (int row = 0; row < n; row++)
            {
                if (row == col) continue;
                double factor = a[row, col];
                if (Math.Abs(factor) < 1e-15) continue;

                for (int k = 0; k < n; k++)
                {
                    a[row, k] -= factor * a[col, k];
                    inv[row, k] -= factor * inv[col, k];
                }
            }
        }

        return inv;
    }

    public static double[] MultiplyMatrixVector(double[,] matrix, double[] vector)
    {
        int rows = matrix.GetLength(0);
        int cols = matrix.GetLength(1);
        if (vector.Length != cols)
        {
            throw new ArgumentException("Matris sütun sayısı vektör uzunluğuna eşit olmalıdır.");
        }

        var result = new double[rows];
        for (int i = 0; i < rows; i++)
        {
            double sum = 0;
            for (int j = 0; j < cols; j++)
            {
                sum += matrix[i, j] * vector[j];
            }
            result[i] = sum;
        }
        return result;
    }

    public static double[,] Multiply3x3(double[,] a, double[,] b)
    {
        var r = new double[3, 3];
        for (int i = 0; i < 3; i++)
        {
            for (int j = 0; j < 3; j++)
            {
                double sum = 0;
                for (int k = 0; k < 3; k++)
                {
                    sum += a[i, k] * b[k, j];
                }
                r[i, j] = sum;
            }
        }
        return r;
    }
}
