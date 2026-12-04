using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BucketSortDemo
{
    public enum StepKind { Scan, Info, Place, Sort, Output }

    /// <summary>Un paso de la animación (una operación del algoritmo).</summary>
    public class AnimStep
    {
        public StepKind Kind;
        public int Item = -1;    // índice del dato original (Scan, Place, Output)
        public int Bucket = -1;  // cubeta involucrada (Place, Sort, Output)
        public int Pos = -1;     // casilla de tmp (Place) o de la salida (Output)
        public int[] Order;      // orden de los datos de la cubeta después de ordenarla (Sort)
        public string Text;      // descripción del paso
    }

    /// <summary>Lista de pasos ya calculada, lista para reproducirse.</summary>
    public class AnimPlan
    {
        public string[] Items;
        public int N { get { return Items.Length; } }
        public int TotalBuckets;
        public int[] Columns;                                   // cubetas que se dibujan
        public Dictionary<int, int> ColPos = new Dictionary<int, int>();
        public int MaxBucketLen;
        public List<AnimStep> Steps = new List<AnimStep>();
        public string Result;
    }

    /// <summary>
    /// Recorre el mismo algoritmo que BucketSorter (mismas fórmulas de índice) pero en vez de
    /// ordenar solo, registra cada operación para poder dibujarla paso a paso.
    /// </summary>
    public static class AnimBuilder
    {
        private static string F(double v) => v.ToString("G6", CultureInfo.InvariantCulture);

        public static AnimPlan Build<T>(T[] data, Func<T, double> key, IComparer<T> comparer,
                                        Func<T, string> fmt, bool desc, KeyMode mode)
        {
            int n = data.Length;
            var plan = new AnimPlan { Items = data.Select(fmt).ToArray() };
            double[] keys = data.Select(key).ToArray();

            // 1. Clave de cada dato, mínimo y máximo
            double min = double.MaxValue, max = double.MinValue;
            for (int i = 0; i < n; i++)
            {
                if (keys[i] < min) min = keys[i];
                if (keys[i] > max) max = keys[i];
                plan.Steps.Add(new AnimStep
                {
                    Kind = StepKind.Scan, Item = i,
                    Text = $"Dato {plan.Items[i]}: clave = {F(keys[i])} → min = {F(min)} · max = {F(max)}"
                });
            }

            // 2. Cantidad de cubetas
            int bucketCount;
            long minInt = 0;
            double range = max - min;
            string cuenta;
            if (mode == KeyMode.Uniform)
            {
                bucketCount = (min == max) ? 1 : n;
                cuenta = $"Cantidad de cubetas = n = {bucketCount}";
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
                cuenta = $"Cantidad de cubetas = ⌊{F(max)}⌋ − ⌊{F(min)}⌋ + 1 = {bucketCount}";
            }
            plan.TotalBuckets = bucketCount;
            plan.Steps.Add(new AnimStep { Kind = StepKind.Info, Text = cuenta });

            // 3. Índice de cada dato, conteo y posiciones iniciales
            int[] idx = new int[n];
            int[] start = new int[bucketCount + 1];
            for (int i = 0; i < n; i++)
            {
                int b;
                if (mode == KeyMode.Uniform)
                    b = (min == max) ? 0 : (int)((keys[i] - min) / range * (n - 1));
                else
                    b = (int)((long)Math.Floor(keys[i]) - minInt);
                if (b < 0) b = 0;
                if (b > bucketCount - 1) b = bucketCount - 1;
                idx[i] = b;
                start[b + 1]++;
            }
            for (int b = 0; b < bucketCount; b++) start[b + 1] += start[b];
            plan.Steps.Add(new AnimStep
            {
                Kind = StepKind.Info,
                Text = "Se cuenta cuántos datos van a cada cubeta y se calcula la posición inicial de cada una (inicio)"
            });

            // 4. Colocar cada dato en su cubeta, uno por uno
            int[] pos = new int[bucketCount];
            Array.Copy(start, pos, bucketCount);
            var contents = new Dictionary<int, List<int>>();
            for (int i = 0; i < n; i++)
            {
                int b = idx[i];
                int p = pos[b]++;
                string formula;
                if (mode == KeyMode.Uniform)
                    formula = (min == max) ? "todas las claves son iguales"
                            : $"⌊({F(keys[i])} − {F(min)}) / {F(range)} × {n - 1}⌋";
                else
                    formula = $"⌊{F(keys[i])}⌋ − ⌊{F(min)}⌋";

                plan.Steps.Add(new AnimStep
                {
                    Kind = StepKind.Place, Item = i, Bucket = b, Pos = p,
                    Text = $"Dato {plan.Items[i]}: idx = {formula} = {b} → cubeta {b}, casilla tmp[{p}]"
                });
                if (!contents.TryGetValue(b, out var lst)) contents[b] = lst = new List<int>();
                lst.Add(i);
            }

            var usedAsc = contents.Keys.OrderBy(b => b).ToList();
            plan.MaxBucketLen = contents.Values.Max(l => l.Count);

            // 5. Ordenar cada cubeta que tenga más de un dato
            plan.Steps.Add(new AnimStep
            {
                Kind = StepKind.Info,
                Text = "Cada cubeta con más de un dato se ordena con Array.Sort; las de un solo dato se omiten"
            });
            foreach (int b in usedAsc)
            {
                var l = contents[b];
                if (l.Count < 2) continue;
                int[] order = l.OrderBy(k => data[k], comparer).ToArray();
                plan.Steps.Add(new AnimStep
                {
                    Kind = StepKind.Sort, Bucket = b, Order = order,
                    Text = $"Array.Sort a la cubeta {b} ({l.Count} datos): " +
                           string.Join(", ", l.Select(k => plan.Items[k])) + " → " +
                           string.Join(", ", order.Select(k => plan.Items[k]))
                });
                contents[b] = order.ToList();
            }

            // 6. Unir las cubetas en orden (al revés si es descendente)
            plan.Steps.Add(new AnimStep
            {
                Kind = StepKind.Info,
                Text = desc ? "Unir: se recorren las cubetas de la última a la primera y cada una de atrás hacia adelante"
                            : "Unir: se recorren las cubetas de la primera a la última"
            });
            var final = new List<int>();
            var outOrder = desc ? Enumerable.Reverse(usedAsc).ToList() : usedAsc;
            int j = 0;
            foreach (int b in outOrder)
            {
                IEnumerable<int> items = desc ? Enumerable.Reverse(contents[b]) : contents[b];
                foreach (int it in items)
                {
                    plan.Steps.Add(new AnimStep
                    {
                        Kind = StepKind.Output, Item = it, Bucket = b, Pos = j,
                        Text = $"Unir: {plan.Items[it]} de la cubeta {b} → salida[{j}]"
                    });
                    final.Add(it);
                    j++;
                }
            }
            plan.Result = string.Join(", ", final.Select(i => plan.Items[i]));

            // Columnas a dibujar: todas si son pocas; si no, solo las que reciben datos
            plan.Columns = bucketCount <= 40 ? Enumerable.Range(0, bucketCount).ToArray() : usedAsc.ToArray();
            for (int c = 0; c < plan.Columns.Length; c++) plan.ColPos[plan.Columns[c]] = c;

            return plan;
        }
    }
}
