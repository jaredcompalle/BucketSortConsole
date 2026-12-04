using System;

namespace BucketSortDemo
{
    public enum Caso { Mejor, Promedio, Peor }

    /// <summary>Una fila de la tabla de mediciones.</summary>
    public class Medicion
    {
        public string Datos;
        public string Claves;
        public string Caso;
        public string Orden;
        public int N;
        public double BucketMs;
        public double ArrayMs;
        public int TotalCubetas;
        public int CubetasUsadas;
        public int CubetaMayor;
        public double Operaciones;
        public bool Correcto;
    }

    /// <summary>Genera arreglos que provocan el mejor, promedio o peor caso según el modo de claves.</summary>
    public static class Generador
    {
        private static int Rango(int n) => (int)Math.Min((long)n, Config.MaxBuckets - 1);

        private static void Mezclar<T>(T[] a, Random rnd)
        {
            for (int i = a.Length - 1; i > 0; i--)
            {
                int j = rnd.Next(i + 1);
                (a[i], a[j]) = (a[j], a[i]);
            }
        }

        // ------------------------------------------------------------
        // Enteros
        // ------------------------------------------------------------
        public static long[] Enteros(int n, Caso caso, KeyMode modo, Random rnd)
        {
            var a = new long[n];

            if (modo == KeyMode.Uniform)
            {
                switch (caso)
                {
                    case Caso.Mejor:     // valores equiespaciados: 1 elemento por cubeta
                        for (int i = 0; i < n; i++) a[i] = i;
                        Mezclar(a, rnd);
                        break;
                    case Caso.Promedio:  // aleatorios en un rango amplio
                        for (int i = 0; i < n; i++) a[i] = rnd.Next(0, 1_000_000);
                        break;
                    default:             // todos juntos (y distintos) + un valor atípico lejano
                        for (int i = 0; i < n; i++) a[i] = rnd.Next(0, 1_000_000);
                        a[n - 1] = 1_000_000_000_000L;
                        break;
                }
            }
            else
            {
                int rango = Rango(n);
                switch (caso)
                {
                    case Caso.Mejor:     // rango ~ n: 1 elemento por cubeta
                        for (int i = 0; i < n; i++) a[i] = i % rango;
                        Mezclar(a, rnd);
                        break;
                    case Caso.Promedio:  // rango moderado (2n)
                        int r = (int)Math.Min(2L * n, Config.MaxBuckets - 1);
                        for (int i = 0; i < n; i++) a[i] = rnd.Next(0, r + 1);
                        break;
                    default:             // rango máximo: millones de cubetas casi vacías
                        for (int i = 0; i < n; i++) a[i] = rnd.Next(0, Config.MaxBuckets);
                        if (n >= 2) { a[0] = 0; a[n - 1] = Config.MaxBuckets - 1; }
                        break;
                }
            }
            return a;
        }

        // ------------------------------------------------------------
        // Decimales
        // ------------------------------------------------------------
        public static double[] Decimales(int n, Caso caso, KeyMode modo, Random rnd)
        {
            var a = new double[n];

            if (modo == KeyMode.Uniform)
            {
                switch (caso)
                {
                    case Caso.Mejor:
                        for (int i = 0; i < n; i++) a[i] = i * 0.37;
                        Mezclar(a, rnd);
                        break;
                    case Caso.Promedio:
                        for (int i = 0; i < n; i++) a[i] = rnd.NextDouble() * 1000;
                        break;
                    default:
                        for (int i = 0; i < n; i++) a[i] = rnd.NextDouble();
                        a[n - 1] = 1e9;
                        break;
                }
            }
            else
            {
                int rango = Rango(n);
                switch (caso)
                {
                    case Caso.Mejor:     // una parte entera distinta por elemento
                        for (int i = 0; i < n; i++) a[i] = (i % rango) + rnd.NextDouble() * 0.99;
                        Mezclar(a, rnd);
                        break;
                    case Caso.Promedio:
                        double r = Math.Min(2.0 * n, Config.MaxBuckets - 1);
                        for (int i = 0; i < n; i++) a[i] = rnd.NextDouble() * r;
                        break;
                    default:             // todos en [0,1): una sola cubeta con n elementos
                        for (int i = 0; i < n; i++) a[i] = rnd.NextDouble();
                        break;
                }
            }
            return a;
        }

        // ------------------------------------------------------------
        // Palabras (el mismo conjunto sirve para ambos modos de claves)
        // ------------------------------------------------------------
        private static string Palabra(Random rnd, int min, int max, Func<char> letra)
        {
            int len = rnd.Next(min, max + 1);
            var c = new char[len];
            for (int i = 0; i < len; i++) c[i] = letra();
            return new string(c);
        }

        public static string[] Palabras(int n, Caso caso, Random rnd)
        {
            var a = new string[n];
            Func<char> uniforme = () => (char)('a' + rnd.Next(26));
            Func<char> sesgada = () => (char)('a' + (int)(26 * rnd.NextDouble() * rnd.NextDouble()));

            for (int i = 0; i < n; i++)
            {
                switch (caso)
                {
                    case Caso.Mejor:    a[i] = Palabra(rnd, 4, 8, uniforme); break;
                    case Caso.Promedio: a[i] = Palabra(rnd, 4, 8, sesgada); break;
                    default:            a[i] = "aaa" + Palabra(rnd, 3, 5, uniforme); break;
                }
            }
            if (caso == Caso.Peor) a[n - 1] = "zzz";   // valor atípico lejano
            return a;
        }
    }
}
