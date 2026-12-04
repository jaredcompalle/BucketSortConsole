using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace BucketSortDemo
{
    /// <summary>Estrategia para repartir los elementos en cubetas.</summary>
    public enum KeyMode
    {
        /// <summary>n cubetas; índice = (clave - min) / (max - min) * (n - 1).</summary>
        Uniform,
        /// <summary>Una cubeta por cada valor entero; índice = floor(clave) - floor(min).</summary>
        Integer
    }

    public static class Config
    {
        /// <summary>Límite de cubetas para el modo de claves enteras (evita agotar la memoria).</summary>
        public const int MaxBuckets = 2_000_000;
    }

    /// <summary>Funciones que convierten una palabra en una clave numérica monótona.</summary>
    public static class KeyHelpers
    {
        /// <summary>Uniforme: primeros 3 caracteres (sin distinguir mayúsculas) como fracción en base 65536.</summary>
        public static double WordKey(string s)
        {
            double key = 0, scale = 1.0 / 65536.0;
            for (int i = 0; i < 3 && i < s.Length; i++)
            {
                key += char.ToUpperInvariant(s[i]) * scale;
                scale /= 65536.0;
            }
            return key;
        }

        /// <summary>Entera: código de la primera letra (sin distinguir mayúsculas).</summary>
        public static double WordFirstCharKey(string s) =>
            s.Length == 0 ? 0 : char.ToUpperInvariant(s[0]);
    }

    public class BucketInfo<T>
    {
        public int Index;
        public long MinInt;
        public KeyMode Mode;
        public Func<long, string> IntegerLabel;
        public T[] Items;

        // La etiqueta se arma solo cuando se pide.
        public string Label => Mode == KeyMode.Uniform
            ? $"Cubeta {Index + 1}"
            : (IntegerLabel != null ? IntegerLabel(MinInt + Index) : $"Clave {MinInt + Index}");
    }

    public class SortResult<T>
    {
        public List<BucketInfo<T>> Buckets = new List<BucketInfo<T>>(); // solo cubetas con datos
        public int TotalBuckets;   // cubetas creadas (vacías o no)
        public int UsedBuckets;    // cubetas con al menos un dato
        public int LargestBucket;  // tamaño de la cubeta más grande
        public double Cost;        // operaciones estimadas: n + cubetas + suma(len * log2(len))
    }

    /// <summary>
    /// Bucket sort genérico por conteo. No crea una lista por cubeta y reutiliza sus arreglos
    /// de trabajo entre llamadas (si se usa la misma instancia), de modo que al medir no se
    /// cuenta el costo de reservar memoria ni de la recolección de basura.
    ///   1) clave e índice de cubeta de cada elemento + conteo por cubeta
    ///   2) suma acumulada de los conteos = posición inicial de cada cubeta
    ///   3) colocar los elementos agrupados por cubeta en un arreglo auxiliar
    ///   4) ordenar cada cubeta (tramo) con el comparador
    /// </summary>
    public sealed class BucketSorter<T>
    {
        private double[] _keys = new double[0];
        private int[] _idx = new int[0];
        private int[] _start = new int[0];
        private int[] _pos = new int[0];
        private T[] _tmp = new T[0];

        /// <param name="key">Clave numérica, monótona respecto al orden real del comparador.</param>
        /// <param name="collectBuckets">Si es false no se guardan las cubetas (solo estadísticas); ideal para medir.</param>
        [MethodImpl(MethodImplOptions.AggressiveOptimization)]
        public SortResult<T> Sort(T[] array, Func<T, double> key, IComparer<T> comparer,
                                  bool descending, KeyMode mode,
                                  Func<long, string> integerLabel = null,
                                  bool collectBuckets = true)
        {
            var result = new SortResult<T>();
            int n = array.Length;
            if (n == 0) return result;

            if (_keys.Length < n)
            {
                _keys = new double[n];
                _idx = new int[n];
                _tmp = new T[n];
            }

            // 1. Claves, mínimo y máximo
            double min = double.MaxValue, max = double.MinValue;
            for (int i = 0; i < n; i++)
            {
                double k = key(array[i]);
                _keys[i] = k;
                if (k < min) min = k;
                if (k > max) max = k;
            }

            // 2. Número de cubetas según el modo
            int bucketCount;
            long minInt = 0;
            double range = max - min;

            if (mode == KeyMode.Uniform)
            {
                bucketCount = (min == max) ? 1 : n;
            }
            else
            {
                double minF = Math.Floor(min), maxF = Math.Floor(max);
                double size = maxF - minF + 1;
                if (size > Config.MaxBuckets)
                    throw new InvalidOperationException(
                        $"El rango de claves enteras necesita {size:N0} cubetas (máximo {Config.MaxBuckets:N0}). " +
                        "Usa claves uniformes para este conjunto de datos.");
                bucketCount = (int)size;
                minInt = (long)minF;
            }

            result.TotalBuckets = bucketCount;

            if (_start.Length < bucketCount + 1) _start = new int[bucketCount + 1];
            else Array.Clear(_start, 0, bucketCount + 1);
            if (_pos.Length < bucketCount) _pos = new int[bucketCount];

            // 3. Índice de cubeta de cada elemento + conteo por cubeta
            for (int i = 0; i < n; i++)
            {
                double k = _keys[i];
                int b;
                if (mode == KeyMode.Uniform)
                    b = (min == max) ? 0 : (int)((k - min) / range * (n - 1));
                else
                    b = (int)((long)Math.Floor(k) - minInt);

                if (b < 0) b = 0;
                if (b > bucketCount - 1) b = bucketCount - 1;

                _idx[i] = b;
                _start[b + 1]++;
            }

            // 4. Posición inicial de cada cubeta (suma acumulada)
            for (int b = 0; b < bucketCount; b++)
                _start[b + 1] += _start[b];

            // 5. Colocar los elementos agrupados por cubeta
            Array.Copy(_start, _pos, bucketCount);
            for (int i = 0; i < n; i++)
                _tmp[_pos[_idx[i]]++] = array[i];

            // 6. Ordenar cada cubeta (tramo) y recolectar estadísticas
            double cost = (double)n + bucketCount;
            for (int b = 0; b < bucketCount; b++)
            {
                int s = _start[b];
                int len = _start[b + 1] - s;
                if (len == 0) continue;

                if (len > 1)
                {
                    Array.Sort(_tmp, s, len, comparer);
                    cost += len * Math.Log2(len);
                }

                result.UsedBuckets++;
                if (len > result.LargestBucket) result.LargestBucket = len;

                if (collectBuckets)
                {
                    T[] items = new T[len];
                    Array.Copy(_tmp, s, items, 0, len);
                    result.Buckets.Add(new BucketInfo<T>
                    {
                        Index = b, MinInt = minInt, Mode = mode,
                        IntegerLabel = integerLabel, Items = items
                    });
                }
            }
            result.Cost = cost;

            // 7. Descendente: se invierte todo (equivale a recorrer las cubetas al revés)
            if (descending)
            {
                Array.Reverse(_tmp, 0, n);
                if (collectBuckets)
                {
                    result.Buckets.Reverse();
                    foreach (var bk in result.Buckets) Array.Reverse(bk.Items);
                }
            }

            Array.Copy(_tmp, array, n);
            return result;
        }
    }
}
