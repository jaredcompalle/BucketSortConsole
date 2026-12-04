using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace BucketSortDemo
{
    /// <summary>Versión de consola de BucketSortDemo: mismo algoritmo, mismos casos y misma animación (en texto).</summary>
    internal static class Program
    {
        private static readonly Random Rnd = new Random();
        private const int NDemo = 20;
        private const int MaxAnim = 200;

        private static readonly string[] NombresTipo = { "Enteros", "Decimales", "Palabras" };

        private static readonly string[] PalabrasEjemplo =
        {
            "manzana", "Zorro", "casa", "Árbol", "perro", "gato", "luna", "sol", "mesa", "naranja",
            "Beta", "alfa", "gamma", "delta", "pera", "uva", "kiwi", "limón", "banco", "cielo",
            "tierra", "fuego", "agua", "viento", "queso", "yogur", "avión", "bola", "carro", "dado"
        };

        // Duración de cada paso (ms) para velocidades 1..10
        private static readonly int[] DuracionMs = { 2000, 1200, 800, 500, 300, 180, 100, 50, 20, 8 };

        // Estado actual (equivale a los controles de la ventana)
        private static int _tipo = 0;                       // 0 enteros, 1 decimales, 2 palabras
        private static KeyMode _modo = KeyMode.Uniform;
        private static bool _desc = false;
        private static string _texto = "";
        private static int _cantidad = 15;
        private static int _velocidad = 5;

        // ------------------------------------------------------------
        // Programa principal y menú
        // ------------------------------------------------------------
        private static void Main()
        {
            try { Console.OutputEncoding = Encoding.UTF8; } catch { }

            GenerarAleatorio();

            while (true)
            {
                MostrarMenu();
                string op = Leer("Opción: ");
                if (op == null) return;

                switch (op.Trim())
                {
                    case "1":
                        _tipo = (_tipo + 1) % 3;
                        GenerarAleatorio();
                        Console.WriteLine($"Tipo de datos: {NombresTipo[_tipo]} (se generaron datos nuevos).");
                        break;
                    case "2":
                        _modo = _modo == KeyMode.Uniform ? KeyMode.Integer : KeyMode.Uniform;
                        Console.WriteLine(Formula());
                        break;
                    case "3":
                        _desc = !_desc;
                        Console.WriteLine("Orden: " + (_desc ? "descendente" : "ascendente"));
                        break;
                    case "4":
                        EscribirDatos();
                        break;
                    case "5":
                        _cantidad = LeerEntero("Cantidad de datos", _cantidad, 1, 100000);
                        GenerarAleatorio();
                        break;
                    case "6":
                        Ordenar();
                        break;
                    case "7":
                        MenuCasos();
                        break;
                    case "8":
                        Animar();
                        break;
                    case "9":
                        _velocidad = LeerEntero("Velocidad de la animación (1 = lenta, 10 = rápida)", _velocidad, 1, 10);
                        break;
                    case "10":
                        MenuMedicion();
                        break;
                    case "0":
                    case "q":
                        return;
                    default:
                        Console.WriteLine("Opción no válida.");
                        break;
                }

                Console.WriteLine();
                Console.Write("Pulsa Enter para volver al menú...");
                if (Console.ReadLine() == null) return;
            }
        }

        private static void MostrarMenu()
        {
            LimpiarPantalla();
            Color(ConsoleColor.Cyan, "=== BUCKET SORT (versión de consola) ===");
            Console.WriteLine();
            Console.WriteLine($"Tipo: {NombresTipo[_tipo]}  |  Claves: {(_modo == KeyMode.Uniform ? "uniformes" : "enteras")}  |  " +
                              $"Orden: {(_desc ? "descendente" : "ascendente")}  |  Velocidad: {_velocidad}/10");
            Console.WriteLine($"Datos ({Separar(_texto).Count()}): {Resumir(Separar(_texto).ToArray(), 12)}");
            Console.WriteLine();
            Console.WriteLine(" 1) Cambiar tipo de datos (enteros / decimales / palabras)");
            Console.WriteLine(" 2) Cambiar claves (uniformes / enteras)");
            Console.WriteLine(" 3) Cambiar orden (ascendente / descendente)");
            Console.WriteLine(" 4) Escribir mis propios datos");
            Console.WriteLine(" 5) Generar datos aleatorios");
            Console.WriteLine(" 6) Ordenar y ver las cubetas");
            Console.WriteLine(" 7) Casos de ejemplo (mejor / promedio / peor)");
            Console.WriteLine(" 8) Animar paso a paso");
            Console.WriteLine(" 9) Velocidad de la animación");
            Console.WriteLine("10) Mediciones con muchos datos (Bucket Sort vs Array.Sort)");
            Console.WriteLine(" 0) Salir");
            Console.WriteLine();
        }

        // ------------------------------------------------------------
        // Entrada / salida auxiliar
        // ------------------------------------------------------------
        private static string Leer(string prompt)
        {
            Console.Write(prompt);
            return Console.ReadLine();
        }

        private static int LeerEntero(string prompt, int def, int min, int max)
        {
            string s = Leer($"{prompt} [{def}]: ");
            if (string.IsNullOrWhiteSpace(s)) return def;
            if (!int.TryParse(s.Trim(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int v))
            {
                Console.WriteLine("Valor no válido; se deja " + def + ".");
                return def;
            }
            if (v < min) v = min;
            if (v > max) v = max;
            return v;
        }

        private static void Color(ConsoleColor c, string texto)
        {
            var old = Console.ForegroundColor;
            Console.ForegroundColor = c;
            Console.WriteLine(texto);
            Console.ForegroundColor = old;
        }

        private static void Pieza(ConsoleColor c, string texto)
        {
            var old = Console.ForegroundColor;
            Console.ForegroundColor = c;
            Console.Write(texto);
            Console.ForegroundColor = old;
        }

        private static void LimpiarPantalla()
        {
            try { Console.Clear(); } catch (IOException) { }
        }

        private static string Resumir(string[] items, int max)
        {
            string s = string.Join(", ", items.Take(max));
            return items.Length > max ? s + $", ... ({items.Length:N0} en total)" : s;
        }

        private static void EscribirDatos()
        {
            Console.WriteLine("Escribe los datos separados por coma, punto y coma o espacio (Enter vacío = no cambiar):");
            string s = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(s)) _texto = s;
        }

        // ------------------------------------------------------------
        // Textos descriptivos
        // ------------------------------------------------------------
        private static string Formula()
        {
            return _modo == KeyMode.Uniform
                ? "Claves uniformes: se crean n cubetas y el índice es  (x − min) / (max − min) × (n − 1).\n" +
                  "Ideal si los datos están repartidos de forma pareja."
                : "Claves enteras: una cubeta por cada valor entero y el índice es  ⌊x⌋ − ⌊min⌋  " +
                  "(cubetas = ⌊max⌋ − ⌊min⌋ + 1).\nIdeal si el rango de valores es pequeño.";
        }

        private static string Describir(Caso caso)
        {
            int tipo = _tipo;

            if (_modo == KeyMode.Uniform)
            {
                switch (caso)
                {
                    case Caso.Mejor:
                        return "MEJOR CASO: los datos están repartidos de forma pareja, cubetas de ~1 elemento → O(n).";
                    case Caso.Promedio:
                        return "CASO PROMEDIO: datos aleatorios; las cubetas quedan pequeñas → casi O(n).";
                    default:
                        return "PEOR CASO: datos concentrados más un valor atípico muy lejano; casi todo cae en " +
                               "UNA sola cubeta → O(n log n) (el costo de ordenar esa cubeta).";
                }
            }

            switch (caso)
            {
                case Caso.Mejor:
                    return tipo == 2
                        ? "MEJOR CASO: las iniciales están repartidas parejo entre las letras; cubetas de tamaño similar."
                        : "MEJOR CASO: el rango de valores es parecido a n; cubetas de ~1 elemento → O(n).";
                case Caso.Promedio:
                    return tipo == 2
                        ? "CASO PROMEDIO: las iniciales están sesgadas hacia las primeras letras; cubetas desiguales."
                        : "CASO PROMEDIO: rango moderado (≈ 2n); pocos elementos por cubeta.";
                default:
                    if (tipo == 0)
                        return "PEOR CASO: rango enorme (hasta 2,000,000 de claves) con pocos datos; " +
                               "millones de cubetas vacías → O(n + rango).";
                    if (tipo == 1)
                        return "PEOR CASO: todos los decimales tienen la misma parte entera; " +
                               "todo cae en UNA sola cubeta → O(n log n).";
                    return "PEOR CASO: casi todas las palabras empiezan con la misma letra; " +
                           "casi todo cae en UNA sola cubeta → O(n log n).";
            }
        }

        // ------------------------------------------------------------
        // Datos de ejemplo
        // ------------------------------------------------------------
        private static void GenerarAleatorio()
        {
            int cnt = _cantidad;
            var items = new List<string>(cnt);

            switch (_tipo)
            {
                case 0:
                    for (int i = 0; i < cnt; i++) items.Add(Rnd.Next(-cnt, 2 * cnt + 1).ToString());
                    break;
                case 1:
                    for (int i = 0; i < cnt; i++)
                        items.Add(Math.Round(Rnd.NextDouble() * (3.0 * cnt) - cnt, 2).ToString(CultureInfo.InvariantCulture));
                    break;
                default:
                    if (cnt <= PalabrasEjemplo.Length)
                        for (int i = 0; i < cnt; i++) items.Add(PalabrasEjemplo[Rnd.Next(PalabrasEjemplo.Length)]);
                    else
                        items.AddRange(Generador.Palabras(cnt, Caso.Mejor, Rnd));
                    break;
            }

            _texto = string.Join(", ", items);
        }

        private static void MenuCasos()
        {
            Console.WriteLine($"Se generan {NDemo} datos del tipo y las claves actuales.");
            Console.WriteLine("1) Mejor caso   2) Promedio   3) Peor caso");
            string op = Leer("Caso: ");
            Caso caso;
            switch ((op ?? "").Trim())
            {
                case "1": caso = Caso.Mejor; break;
                case "2": caso = Caso.Promedio; break;
                case "3": caso = Caso.Peor; break;
                default: Console.WriteLine("Opción no válida."); return;
            }
            CasoEjemplo(caso);
        }

        private static void CasoEjemplo(Caso caso)
        {
            switch (_tipo)
            {
                case 0:
                    _texto = string.Join(", ", Generador.Enteros(NDemo, caso, _modo, Rnd));
                    break;
                case 1:
                    _texto = string.Join(", ", Generador.Decimales(NDemo, caso, _modo, Rnd)
                        .Select(x => Math.Round(x, 3).ToString(CultureInfo.InvariantCulture)));
                    break;
                default:
                    _texto = string.Join(", ", Generador.Palabras(NDemo, caso, Rnd));
                    break;
            }

            Ordenar();
            Console.WriteLine();
            Color(ConsoleColor.Yellow, Describir(caso));
        }

        // ------------------------------------------------------------
        // Ordenamiento con visualización de cubetas
        // ------------------------------------------------------------
        private static void Ordenar()
        {
            try
            {
                switch (_tipo)
                {
                    case 0: // Enteros
                        Ejecutar(Separar(_texto).Select(ParseEntero).ToArray(),
                                 x => (double)x, Comparer<long>.Default,
                                 x => x.ToString(), n => $"Clave {n}");
                        break;

                    case 1: // Decimales
                        Ejecutar(Separar(_texto).Select(ParseDecimal).ToArray(),
                                 x => x, Comparer<double>.Default,
                                 x => x.ToString(CultureInfo.InvariantCulture),
                                 n => $"[{n}, {n + 1})");
                        break;

                    default: // Palabras
                        Ejecutar(Separar(_texto).ToArray(),
                                 _modo == KeyMode.Uniform
                                     ? (Func<string, double>)KeyHelpers.WordKey
                                     : KeyHelpers.WordFirstCharKey,
                                 StringComparer.OrdinalIgnoreCase,
                                 x => x, n => $"Inicial '{(char)n}'");
                        break;
                }
            }
            catch (FormatException ex)
            {
                Color(ConsoleColor.Red, "Dato inválido: " + ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                Color(ConsoleColor.Red, "Rango demasiado grande: " + ex.Message);
            }
        }

        private static void Ejecutar<T>(T[] datos, Func<T, double> key, IComparer<T> comparer,
                                        Func<T, string> fmt, Func<long, string> etiquetaEntera)
        {
            if (datos.Length == 0)
            {
                Console.WriteLine("No hay datos para ordenar.");
                return;
            }

            const int MaxMostrar = 60;
            string[] entrada = datos.Select(fmt).ToArray();

            var sorter = new BucketSorter<T>();
            var sw = Stopwatch.StartNew();
            SortResult<T> r = sorter.Sort(datos, key, comparer, _desc, _modo, etiquetaEntera);
            sw.Stop();

            Console.WriteLine();
            Color(ConsoleColor.Cyan, "Entrada:");
            Console.WriteLine("  " + Resumir(entrada, 200));
            Console.WriteLine();
            Color(ConsoleColor.Cyan, "Cubetas (solo las que tienen datos):");
            int mostradas = 0;
            foreach (var b in r.Buckets)
            {
                if (mostradas++ >= MaxMostrar)
                {
                    Console.WriteLine($"  ... y {r.Buckets.Count - MaxMostrar:N0} cubetas más");
                    break;
                }
                Console.WriteLine($"  {b.Label,-22}: [ {Resumir(b.Items.Select(fmt).ToArray(), 30)} ]");
            }

            Console.WriteLine();
            Color(ConsoleColor.Green, "Salida:");
            Console.WriteLine("  " + Resumir(datos.Select(fmt).ToArray(), 200));
            Console.WriteLine();
            Console.WriteLine($"{datos.Length:N0} elementos | " +
                              $"{(_modo == KeyMode.Uniform ? "claves uniformes" : "claves enteras")} | " +
                              $"{r.TotalBuckets:N0} cubetas ({r.UsedBuckets:N0} con datos, la mayor tiene {r.LargestBucket:N0}) | " +
                              $"≈ {r.Cost:N0} operaciones | " +
                              $"{(_desc ? "descendente" : "ascendente")} | " +
                              $"{sw.Elapsed.TotalMilliseconds:F4} ms");
        }

        // ------------------------------------------------------------
        // Mediciones con muchos datos
        // ------------------------------------------------------------
        private static void MenuMedicion()
        {
            int n = LeerEntero("Cantidad de datos N", 100000, 2, 10_000_000);
            Console.WriteLine("1) Mejor   2) Promedio   3) Peor   4) Los tres");
            string op = (Leer("Caso: ") ?? "").Trim();

            Caso[] casos;
            switch (op)
            {
                case "1": casos = new[] { Caso.Mejor }; break;
                case "2": casos = new[] { Caso.Promedio }; break;
                case "3": casos = new[] { Caso.Peor }; break;
                case "4": casos = new[] { Caso.Mejor, Caso.Promedio, Caso.Peor }; break;
                default: Console.WriteLine("Opción no válida."); return;
            }

            var filas = new List<Medicion>();
            try
            {
                foreach (Caso caso in casos)
                {
                    Console.WriteLine();
                    Color(ConsoleColor.Yellow, Describir(caso));
                    Console.WriteLine($"Generando y midiendo el caso {caso.ToString().ToLower()} con {n:N0} datos...");
                    filas.Add(Medir(_tipo, _modo, caso, n, _desc));
                }
            }
            catch (InvalidOperationException ex)
            {
                Color(ConsoleColor.Red, "Rango demasiado grande: " + ex.Message);
            }
            catch (OutOfMemoryException)
            {
                Color(ConsoleColor.Red, "No hay memoria suficiente para este N. Prueba con un valor menor.");
            }

            if (filas.Count == 0) return;

            Console.WriteLine();
            string[] cab = { "Datos", "Claves", "Caso", "N", "Orden", "Bucket ms", "Array ms", "Cubetas", "Usadas", "Mayor", "Operaciones", "OK" };
            var tabla = new List<string[]> { cab };
            foreach (var m in filas)
                tabla.Add(new[]
                {
                    m.Datos, m.Claves, m.Caso, m.N.ToString("N0"), m.Orden,
                    m.BucketMs.ToString("N3"), m.ArrayMs.ToString("N3"),
                    m.TotalCubetas.ToString("N0"), m.CubetasUsadas.ToString("N0"),
                    m.CubetaMayor.ToString("N0"), m.Operaciones.ToString("N0"),
                    m.Correcto ? "Sí" : "NO"
                });

            int[] ancho = new int[cab.Length];
            foreach (var fila in tabla)
                for (int c = 0; c < fila.Length; c++)
                    ancho[c] = Math.Max(ancho[c], fila[c].Length);

            for (int f = 0; f < tabla.Count; f++)
            {
                var sb = new StringBuilder();
                for (int c = 0; c < cab.Length; c++)
                {
                    // texto a la izquierda en las primeras columnas; números a la derecha
                    string celda = c <= 2 || c == 4 ? tabla[f][c].PadRight(ancho[c]) : tabla[f][c].PadLeft(ancho[c]);
                    sb.Append(celda).Append("  ");
                }
                Console.WriteLine(sb.ToString().TrimEnd());
                if (f == 0) Console.WriteLine(new string('-', Math.Min(sb.Length, 150)));
            }

            Console.WriteLine();
            Console.WriteLine("Tiempo = mejor de varias corridas con los buffers ya reservados (sin contar reserva de memoria\n" +
                              "ni calentamiento). \"Operaciones\" es una estimación teórica: n + cubetas + Σ len·log₂(len).\n" +
                              "Consejo: ejecuta con  dotnet run -c Release  para tiempos representativos.");
        }

        private static Medicion Medir(int tipo, KeyMode modo, Caso caso, int n, bool desc)
        {
            var rnd = new Random();

            switch (tipo)
            {
                case 0:
                    return MedirDatos("Enteros", Generador.Enteros(n, caso, modo, rnd),
                                      x => (double)x, Comparer<long>.Default, modo, caso, desc);
                case 1:
                    return MedirDatos("Decimales", Generador.Decimales(n, caso, modo, rnd),
                                      x => x, Comparer<double>.Default, modo, caso, desc);
                default:
                    return MedirDatos("Palabras", Generador.Palabras(n, caso, rnd),
                                      modo == KeyMode.Uniform
                                          ? (Func<string, double>)KeyHelpers.WordKey
                                          : KeyHelpers.WordFirstCharKey,
                                      StringComparer.OrdinalIgnoreCase, modo, caso, desc);
            }
        }

        private static Medicion MedirDatos<T>(string nombre, T[] original, Func<T, double> key,
                                              IComparer<T> cmp, KeyMode modo, Caso caso, bool desc)
        {
            int n = original.Length;
            var sorter = new BucketSorter<T>();   // se reutiliza: sus buffers se reservan en el calentamiento

            // Calentamiento (no se mide): JIT + reserva de buffers con el tamaño real
            int calentamientos = n <= 100_000 ? 3 : 1;
            for (int w = 0; w < calentamientos; w++)
            {
                sorter.Sort((T[])original.Clone(), key, cmp, desc, modo, null, false);
                Array.Sort((T[])original.Clone(), cmp);
            }

            int repeticiones = n <= 100_000 ? 10 : n <= 500_000 ? 5 : 3;
            double mejorBucket = double.MaxValue, mejorArray = double.MaxValue;
            SortResult<T> res = null;
            T[] ordenado = null, referencia = null;

            for (int r = 0; r < repeticiones; r++)
            {
                // Las copias y la limpieza de memoria quedan FUERA del cronómetro
                T[] copiaB = (T[])original.Clone();
                T[] copiaA = (T[])original.Clone();
                GC.Collect();
                GC.WaitForPendingFinalizers();

                var sw = Stopwatch.StartNew();
                res = sorter.Sort(copiaB, key, cmp, desc, modo, null, false);
                sw.Stop();
                mejorBucket = Math.Min(mejorBucket, sw.Elapsed.TotalMilliseconds);

                sw.Restart();
                Array.Sort(copiaA, cmp);
                sw.Stop();
                mejorArray = Math.Min(mejorArray, sw.Elapsed.TotalMilliseconds);

                ordenado = copiaB;
                referencia = copiaA;
            }

            return new Medicion
            {
                Datos = nombre,
                Claves = modo == KeyMode.Uniform ? "Uniformes" : "Enteras",
                Caso = caso == Caso.Mejor ? "Mejor" : caso == Caso.Peor ? "Peor" : "Promedio",
                Orden = desc ? "Desc" : "Asc",
                N = n,
                BucketMs = mejorBucket,
                ArrayMs = mejorArray,
                TotalCubetas = res.TotalBuckets,
                CubetasUsadas = res.UsedBuckets,
                CubetaMayor = res.LargestBucket,
                Operaciones = res.Cost,
                Correcto = Coinciden(ordenado, referencia, cmp, desc)
            };
        }

        /// <summary>Compara el resultado de Bucket Sort con el de Array.Sort (invertido si es descendente).</summary>
        private static bool Coinciden<T>(T[] obtenido, T[] referenciaAsc, IComparer<T> cmp, bool desc)
        {
            int n = obtenido.Length;
            for (int i = 0; i < n; i++)
            {
                T esperado = desc ? referenciaAsc[n - 1 - i] : referenciaAsc[i];
                if (cmp.Compare(obtenido[i], esperado) != 0) return false;
            }
            return true;
        }

        // ------------------------------------------------------------
        // Animación paso a paso (en texto)
        // ------------------------------------------------------------
        private static void Animar()
        {
            try
            {
                AnimPlan plan;
                switch (_tipo)
                {
                    case 0:
                    {
                        long[] d = Separar(_texto).Select(ParseEntero).ToArray();
                        if (!HayCupo(d.Length)) return;
                        plan = AnimBuilder.Build(d, x => (double)x, Comparer<long>.Default,
                                                 x => x.ToString(), _desc, _modo);
                        break;
                    }
                    case 1:
                    {
                        double[] d = Separar(_texto).Select(ParseDecimal).ToArray();
                        if (!HayCupo(d.Length)) return;
                        plan = AnimBuilder.Build(d, x => x, Comparer<double>.Default,
                                                 x => x.ToString(CultureInfo.InvariantCulture), _desc, _modo);
                        break;
                    }
                    default:
                    {
                        string[] d = Separar(_texto).ToArray();
                        if (!HayCupo(d.Length)) return;
                        plan = AnimBuilder.Build(d,
                                                 _modo == KeyMode.Uniform
                                                     ? (Func<string, double>)KeyHelpers.WordKey
                                                     : KeyHelpers.WordFirstCharKey,
                                                 StringComparer.OrdinalIgnoreCase, x => x, _desc, _modo);
                        break;
                    }
                }

                Reproducir(plan);
            }
            catch (FormatException ex)
            {
                Color(ConsoleColor.Red, "Dato inválido: " + ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                Color(ConsoleColor.Red, "Rango demasiado grande: " + ex.Message);
            }
        }

        private static bool HayCupo(int n)
        {
            if (n == 0)
            {
                Console.WriteLine("No hay datos para animar.");
                return false;
            }
            if (n > MaxAnim)
            {
                Console.WriteLine($"Para animar se permiten hasta {MaxAnim} datos (hay {n:N0}). " +
                                  "Baja la cantidad aleatoria, o usa «Ordenar» para ordenar sin animación.");
                return false;
            }
            return true;
        }

        private static void Reproducir(AnimPlan plan)
        {
            int total = plan.Steps.Count;
            int paso = 0;
            bool auto = false;

            while (paso < total)
            {
                Dibujar(plan, paso);

                if (auto)
                {
                    // Cualquier tecla pausa la reproducción automática
                    if (Esperar(DuracionMs[_velocidad - 1])) auto = false;
                    else paso++;
                    continue;
                }

                Console.WriteLine();
                Console.Write("[Enter] siguiente · [a] automático · [s] ir al final · [q] salir: ");
                string r = Console.ReadLine();
                if (r == null) return;
                r = r.Trim().ToLowerInvariant();

                if (r == "q") return;
                if (r == "a") auto = true;
                else if (r == "s") paso = total;
                else paso++;
            }

            Dibujar(plan, total);
        }

        /// <summary>Espera ms milisegundos. Devuelve true si se pulsó una tecla (y la consume).</summary>
        private static bool Esperar(int ms)
        {
            if (Console.IsInputRedirected)
            {
                Thread.Sleep(ms);
                return false;
            }

            var sw = Stopwatch.StartNew();
            while (sw.ElapsedMilliseconds < ms)
            {
                if (Console.KeyAvailable)
                {
                    Console.ReadKey(true);
                    return true;
                }
                Thread.Sleep(5);
            }
            return false;
        }

        private static void Aplicar(AnimStep st, bool[] placed, ref int scanned,
                                    Dictionary<int, List<int>> cont, int[] outItems)
        {
            switch (st.Kind)
            {
                case StepKind.Scan:
                    scanned = st.Item + 1;
                    break;
                case StepKind.Place:
                    placed[st.Item] = true;
                    if (!cont.TryGetValue(st.Bucket, out var l)) cont[st.Bucket] = l = new List<int>();
                    l.Add(st.Item);
                    break;
                case StepKind.Sort:
                    cont[st.Bucket] = st.Order.ToList();
                    break;
                case StepKind.Output:
                    cont[st.Bucket].Remove(st.Item);
                    outItems[st.Pos] = st.Item;
                    break;
            }
        }

        /// <summary>Dibuja el estado después de aplicar el paso indicado (paso == total: estado final).</summary>
        private static void Dibujar(AnimPlan plan, int paso)
        {
            int n = plan.N;
            var steps = plan.Steps;

            var placed = new bool[n];
            int scanned = 0;
            var cont = new Dictionary<int, List<int>>();
            var outItems = new int[n];
            for (int i = 0; i < n; i++) outItems[i] = -1;

            int upto = Math.Min(paso + 1, steps.Count);
            for (int s = 0; s < upto; s++) Aplicar(steps[s], placed, ref scanned, cont, outItems);

            AnimStep cur = paso < steps.Count ? steps[paso] : null;

            LimpiarPantalla();
            Color(ConsoleColor.Cyan, "=== BUCKET SORT: animación paso a paso ===");
            if (cur != null)
                Color(ConsoleColor.Yellow, $"Paso {paso + 1} de {steps.Count}: {cur.Text}");
            else
                Color(ConsoleColor.Green, $"Listo: los {n} datos quedaron ordenados.");
            Console.WriteLine();

            // Fila de datos
            Color(ConsoleColor.White, "Datos:");
            Console.Write("  ");
            for (int i = 0; i < n; i++)
            {
                ConsoleColor c = placed[i] ? ConsoleColor.DarkGray
                               : i < scanned ? ConsoleColor.Yellow
                               : ConsoleColor.Blue;
                if (cur != null && cur.Item == i && cur.Kind != StepKind.Output) c = ConsoleColor.Cyan;
                Pieza(c, $"[{plan.Items[i]}] ");
            }
            Console.WriteLine();
            Console.WriteLine();

            // Cubetas
            bool todas = plan.Columns.Length <= 20;
            Color(ConsoleColor.White, $"Cubetas ({plan.TotalBuckets:N0} en total" +
                                      (plan.Columns.Length == plan.TotalBuckets ? ")" : "; se muestran solo las que reciben datos)"));
            const int MaxLineas = 30;
            int lineas = 0, omitidas = 0;
            foreach (int b in plan.Columns)
            {
                cont.TryGetValue(b, out var lst);
                bool hot = cur != null && cur.Bucket == b;
                bool vacia = lst == null || lst.Count == 0;
                if (!todas && !hot && vacia) continue;

                if (lineas >= MaxLineas) { omitidas++; continue; }
                lineas++;

                Pieza(hot ? ConsoleColor.Yellow : ConsoleColor.Gray, (hot ? "> " : "  ") + $"cubeta {b,6}: ");
                if (!vacia)
                {
                    foreach (int it in lst)
                    {
                        ConsoleColor c = hot && cur.Kind == StepKind.Sort ? ConsoleColor.Magenta : ConsoleColor.Green;
                        if (cur != null && cur.Item == it && cur.Kind != StepKind.Scan) c = ConsoleColor.Cyan;
                        Pieza(c, $"[{plan.Items[it]}] ");
                    }
                }
                Console.WriteLine();
            }
            if (lineas == 0) Console.WriteLine("  (todas vacías por ahora)");
            if (omitidas > 0) Console.WriteLine($"  ... y {omitidas:N0} cubetas más con datos");
            Console.WriteLine();

            // Salida
            Color(ConsoleColor.White, "Salida:");
            Console.Write("  ");
            for (int j = 0; j < n; j++)
            {
                if (outItems[j] < 0)
                    Pieza(ConsoleColor.DarkGray, "[_] ");
                else
                    Pieza(cur != null && cur.Kind == StepKind.Output && cur.Pos == j ? ConsoleColor.Cyan : ConsoleColor.Green,
                          $"[{plan.Items[outItems[j]]}] ");
            }
            Console.WriteLine();

            if (cur == null)
            {
                Console.WriteLine();
                Console.WriteLine("Resultado: " + plan.Result);
            }
        }

        // ------------------------------------------------------------
        // Lectura de datos
        // ------------------------------------------------------------
        private static IEnumerable<string> Separar(string texto) =>
            texto.Split(new[] { ',', ';', ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);

        private static long ParseEntero(string s)
        {
            if (!long.TryParse(s, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long v))
                throw new FormatException($"\"{s}\" no es un entero válido.");
            return v;
        }

        private static double ParseDecimal(string s)
        {
            if (!double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double v)
                || double.IsNaN(v) || double.IsInfinity(v))
                throw new FormatException($"\"{s}\" no es un decimal válido (usa punto, ej. 3.14).");
            return v;
        }
    }
}
