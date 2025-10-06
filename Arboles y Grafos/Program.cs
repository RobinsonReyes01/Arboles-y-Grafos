using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics;
using System.IO;

namespace SistemaVuelosYGrafos
{
    // ==================== ESTRUCTURAS DE DATOS ====================

    // Clase para representar un vuelo
    public class Vuelo
    {
        public string Origen { get; set; }
        public string Destino { get; set; }
        public decimal Precio { get; set; }
        public int Duracion { get; set; } // en minutos
        public string Aerolinea { get; set; }

        public override string ToString()
        {
            return $"{Origen} -> {Destino} | ${Precio} | {Duracion}min | {Aerolinea}";
        }
    }

    // Nodo para el árbol
    public class NodoArbol<T>
    {
        public T Valor { get; set; }
        public List<NodoArbol<T>> Hijos { get; set; }

        public NodoArbol(T valor)
        {
            Valor = valor;
            Hijos = new List<NodoArbol<T>>();
        }
    }

    // Grafo dirigido con pesos
    public class Grafo
    {
        private Dictionary<string, Dictionary<string, decimal>> adyacencias;

        public Grafo()
        {
            adyacencias = new Dictionary<string, Dictionary<string, decimal>>();
        }

        public void AgregarVertice(string vertice)
        {
            if (!adyacencias.ContainsKey(vertice))
                adyacencias[vertice] = new Dictionary<string, decimal>();
        }

        public void AgregarArista(string origen, string destino, decimal peso)
        {
            AgregarVertice(origen);
            AgregarVertice(destino);
            adyacencias[origen][destino] = peso;
        }

        public Dictionary<string, Dictionary<string, decimal>> ObtenerAdyacencias()
        {
            return adyacencias;
        }

        public List<string> ObtenerVertices()
        {
            return adyacencias.Keys.ToList();
        }

        // Cálculo de Centralidad de Grado
        public Dictionary<string, int> CentralidadGrado()
        {
            var centralidad = new Dictionary<string, int>();

            foreach (var vertice in adyacencias.Keys)
            {
                int gradoSalida = adyacencias[vertice].Count;
                int gradoEntrada = adyacencias.Values.Count(adj => adj.ContainsKey(vertice));
                centralidad[vertice] = gradoSalida + gradoEntrada;
            }

            return centralidad;
        }

        // Cálculo de Centralidad de Cercanía (Closeness)
        public Dictionary<string, double> CentralidadCercania()
        {
            var centralidad = new Dictionary<string, double>();
            var vertices = ObtenerVertices();

            foreach (var origen in vertices)
            {
                var distancias = Dijkstra(origen);
                double sumaDistancias = distancias.Values.Where(d => d < double.MaxValue).Sum();

                if (sumaDistancias > 0)
                    centralidad[origen] = (vertices.Count - 1) / sumaDistancias;
                else
                    centralidad[origen] = 0;
            }

            return centralidad;
        }

        // Cálculo de Centralidad de Intermediación (Betweenness)
        public Dictionary<string, double> CentralidadIntermediacion()
        {
            var centralidad = new Dictionary<string, double>();
            var vertices = ObtenerVertices();

            foreach (var v in vertices)
                centralidad[v] = 0;

            foreach (var s in vertices)
            {
                var pila = new Stack<string>();
                var predecesores = new Dictionary<string, List<string>>();
                var sigma = new Dictionary<string, int>();
                var distancia = new Dictionary<string, int>();

                foreach (var v in vertices)
                {
                    predecesores[v] = new List<string>();
                    sigma[v] = 0;
                    distancia[v] = -1;
                }

                sigma[s] = 1;
                distancia[s] = 0;
                var cola = new Queue<string>();
                cola.Enqueue(s);

                while (cola.Count > 0)
                {
                    var v = cola.Dequeue();
                    pila.Push(v);

                    if (adyacencias.ContainsKey(v))
                    {
                        foreach (var w in adyacencias[v].Keys)
                        {
                            if (distancia[w] < 0)
                            {
                                cola.Enqueue(w);
                                distancia[w] = distancia[v] + 1;
                            }

                            if (distancia[w] == distancia[v] + 1)
                            {
                                sigma[w] += sigma[v];
                                predecesores[w].Add(v);
                            }
                        }
                    }
                }

                var delta = new Dictionary<string, double>();
                foreach (var v in vertices)
                    delta[v] = 0;

                while (pila.Count > 0)
                {
                    var w = pila.Pop();
                    foreach (var v in predecesores[w])
                    {
                        delta[v] += (sigma[v] / (double)sigma[w]) * (1 + delta[w]);
                    }
                    if (w != s)
                        centralidad[w] += delta[w];
                }
            }

            return centralidad;
        }

        // Algoritmo de Dijkstra para caminos más cortos
        public Dictionary<string, double> Dijkstra(string origen)
        {
            var distancias = new Dictionary<string, double>();
            var visitados = new HashSet<string>();
            var vertices = ObtenerVertices();

            foreach (var v in vertices)
                distancias[v] = double.MaxValue;

            distancias[origen] = 0;

            while (visitados.Count < vertices.Count)
            {
                string actual = null;
                double menorDist = double.MaxValue;

                foreach (var v in vertices)
                {
                    if (!visitados.Contains(v) && distancias[v] < menorDist)
                    {
                        menorDist = distancias[v];
                        actual = v;
                    }
                }

                if (actual == null || menorDist == double.MaxValue)
                    break;

                visitados.Add(actual);

                if (adyacencias.ContainsKey(actual))
                {
                    foreach (var vecino in adyacencias[actual])
                    {
                        double nuevaDist = distancias[actual] + (double)vecino.Value;
                        if (nuevaDist < distancias[vecino.Key])
                            distancias[vecino.Key] = nuevaDist;
                    }
                }
            }

            return distancias;
        }
    }

    // ==================== SISTEMA DE VUELOS ====================

    public class SistemaVuelos
    {
        private List<Vuelo> baseDatosVuelos;
        private Grafo grafoVuelos;

        public SistemaVuelos()
        {
            baseDatosVuelos = new List<Vuelo>();
            grafoVuelos = new Grafo();
            InicializarBaseDatos();
        }

        private void InicializarBaseDatos()
        {
            // Base de datos ficticia de vuelos
            var vuelos = new[]
            {
                new Vuelo { Origen = "Quito", Destino = "Guayaquil", Precio = 89.99m, Duracion = 45, Aerolinea = "TAME" },
                new Vuelo { Origen = "Quito", Destino = "Cuenca", Precio = 79.99m, Duracion = 50, Aerolinea = "Avianca" },
                new Vuelo { Origen = "Quito", Destino = "Miami", Precio = 350.00m, Duracion = 240, Aerolinea = "LATAM" },
                new Vuelo { Origen = "Guayaquil", Destino = "Quito", Precio = 85.99m, Duracion = 45, Aerolinea = "TAME" },
                new Vuelo { Origen = "Guayaquil", Destino = "Miami", Precio = 320.00m, Duracion = 220, Aerolinea = "Copa" },
                new Vuelo { Origen = "Guayaquil", Destino = "Lima", Precio = 180.00m, Duracion = 120, Aerolinea = "LATAM" },
                new Vuelo { Origen = "Cuenca", Destino = "Quito", Precio = 75.00m, Duracion = 50, Aerolinea = "Avianca" },
                new Vuelo { Origen = "Miami", Destino = "NewYork", Precio = 150.00m, Duracion = 180, Aerolinea = "American" },
                new Vuelo { Origen = "Lima", Destino = "Bogota", Precio = 200.00m, Duracion = 150, Aerolinea = "Avianca" },
                new Vuelo { Origen = "Bogota", Destino = "Miami", Precio = 280.00m, Duracion = 210, Aerolinea = "Copa" },
                new Vuelo { Origen = "Lima", Destino = "Quito", Precio = 190.00m, Duracion = 130, Aerolinea = "LATAM" },
                new Vuelo { Origen = "Cuenca", Destino = "Guayaquil", Precio = 65.00m, Duracion = 40, Aerolinea = "TAME" }
            };

            baseDatosVuelos.AddRange(vuelos);

            // Construir grafo de vuelos
            foreach (var vuelo in vuelos)
            {
                grafoVuelos.AgregarArista(vuelo.Origen, vuelo.Destino, vuelo.Precio);
            }
        }

        public List<Vuelo> BuscarVuelosBaratos(decimal precioMaximo)
        {
            var sw = Stopwatch.StartNew();
            var resultado = baseDatosVuelos.Where(v => v.Precio <= precioMaximo)
                                          .OrderBy(v => v.Precio)
                                          .ToList();
            sw.Stop();
            Console.WriteLine($"\n Tiempo de búsqueda: {sw.ElapsedTicks} ticks ({sw.Elapsed.TotalMilliseconds:F4} ms)");
            return resultado;
        }

        public List<Vuelo> BuscarVuelosPorRuta(string origen, string destino)
        {
            var sw = Stopwatch.StartNew();
            var resultado = baseDatosVuelos.Where(v => v.Origen == origen && v.Destino == destino)
                                          .OrderBy(v => v.Precio)
                                          .ToList();
            sw.Stop();
            Console.WriteLine($"\n Tiempo de búsqueda: {sw.ElapsedTicks} ticks ({sw.Elapsed.TotalMilliseconds:F4} ms)");
            return resultado;
        }

        public Grafo ObtenerGrafoVuelos()
        {
            return grafoVuelos;
        }

        public void MostrarTodosLosVuelos()
        {
            Console.WriteLine("\n═══════════════════════════════════════════════════");
            Console.WriteLine(" BASE DE DATOS DE VUELOS");
            Console.WriteLine("═══════════════════════════════════════════════════");

            foreach (var vuelo in baseDatosVuelos)
            {
                Console.WriteLine($"  ✈  {vuelo}");
            }

            Console.WriteLine($"\nTotal de vuelos: {baseDatosVuelos.Count}");
        }
    }

    // ==================== VISUALIZACIÓN ====================

    public class Visualizador
    {
        public static void DibujarGrafo(Grafo grafo, string titulo)
        {
            Console.WriteLine($"\n{'═',60}");
            Console.WriteLine($" {titulo}");
            Console.WriteLine($"{'═',60}");

            var adyacencias = grafo.ObtenerAdyacencias();

            foreach (var vertice in adyacencias)
            {
                Console.WriteLine($"\n[{vertice.Key}]");
                foreach (var conexion in vertice.Value)
                {
                    Console.WriteLine($"  └──> {conexion.Key} (peso: {conexion.Value})");
                }
            }
        }

        public static void DibujarArbol<T>(NodoArbol<T> raiz, string titulo, string prefijo = "", bool esUltimo = true)
        {
            if (prefijo == "")
            {
                Console.WriteLine($"\n{'═',60}");
                Console.WriteLine($" {titulo}");
                Console.WriteLine($"{'═',60}\n");
            }

            Console.WriteLine(prefijo + (esUltimo ? "└── " : "├── ") + raiz.Valor);

            for (int i = 0; i < raiz.Hijos.Count; i++)
            {
                var hijo = raiz.Hijos[i];
                var nuevoPrefijo = prefijo + (esUltimo ? "    " : "│   ");
                DibujarArbol(hijo, titulo, nuevoPrefijo, i == raiz.Hijos.Count - 1);
            }
        }

        public static void MostrarMetricasCentralidad(Grafo grafo)
        {
            Console.WriteLine("\n╔════════════════════════════════════════════════════╗");
            Console.WriteLine("║        MÉTRICAS DE CENTRALIDAD                  ║");
            Console.WriteLine("╚════════════════════════════════════════════════════╝");

            var sw = Stopwatch.StartNew();

            // Centralidad de Grado
            Console.WriteLine("\n🎯 CENTRALIDAD DE GRADO:");
            Console.WriteLine("   (Número de conexiones directas)");
            var grado = grafo.CentralidadGrado();
            foreach (var item in grado.OrderByDescending(x => x.Value))
            {
                Console.WriteLine($"   {item.Key,-15} : {item.Value,3} conexiones");
            }

            // Centralidad de Cercanía
            Console.WriteLine("\n CENTRALIDAD DE CERCANÍA:");
            Console.WriteLine("   (Qué tan cerca está de otros nodos)");
            var cercania = grafo.CentralidadCercania();
            foreach (var item in cercania.OrderByDescending(x => x.Value))
            {
                Console.WriteLine($"   {item.Key,-15} : {item.Value,8:F4}");
            }

            // Centralidad de Intermediación
            Console.WriteLine("\n CENTRALIDAD DE INTERMEDIACIÓN:");
            Console.WriteLine("   (Importancia como puente entre nodos)");
            var intermediacion = grafo.CentralidadIntermediacion();
            foreach (var item in intermediacion.OrderByDescending(x => x.Value))
            {
                Console.WriteLine($"   {item.Key,-15} : {item.Value,8:F4}");
            }

            sw.Stop();
            Console.WriteLine($"\nTiempo total de cálculo: {sw.ElapsedMilliseconds} ms");
        }
    }

    // ==================== EJEMPLOS Y ANÁLISIS ====================

    public class EjemplosGrafos
    {
        public static Grafo CrearGrafoRedSocial()
        {
            var grafo = new Grafo();

            // Simulación de red social con "influencia"
            grafo.AgregarArista("Ana", "Bob", 5);
            grafo.AgregarArista("Ana", "Carlos", 8);
            grafo.AgregarArista("Bob", "Diana", 6);
            grafo.AgregarArista("Carlos", "Diana", 4);
            grafo.AgregarArista("Carlos", "Elena", 7);
            grafo.AgregarArista("Diana", "Elena", 3);
            grafo.AgregarArista("Elena", "Francisco", 5);
            grafo.AgregarArista("Francisco", "Ana", 2);

            return grafo;
        }

        public static Grafo CrearGrafoCarreteras()
        {
            var grafo = new Grafo();

            // Simulación de red de carreteras (distancias en km)
            grafo.AgregarArista("CiudadA", "CiudadB", 100);
            grafo.AgregarArista("CiudadA", "CiudadC", 150);
            grafo.AgregarArista("CiudadB", "CiudadD", 80);
            grafo.AgregarArista("CiudadC", "CiudadD", 120);
            grafo.AgregarArista("CiudadB", "CiudadE", 90);
            grafo.AgregarArista("CiudadD", "CiudadE", 60);
            grafo.AgregarArista("CiudadE", "CiudadF", 110);

            return grafo;
        }
    }

    public class EjemplosArboles
    {
        public static NodoArbol<string> CrearArbolOrganizacional()
        {
            var ceo = new NodoArbol<string>("CEO");

            var cto = new NodoArbol<string>("CTO");
            var cfo = new NodoArbol<string>("CFO");
            var coo = new NodoArbol<string>("COO");

            ceo.Hijos.Add(cto);
            ceo.Hijos.Add(cfo);
            ceo.Hijos.Add(coo);

            cto.Hijos.Add(new NodoArbol<string>("Jefe Desarrollo"));
            cto.Hijos.Add(new NodoArbol<string>("Jefe Infraestructura"));

            cfo.Hijos.Add(new NodoArbol<string>("Contador"));
            cfo.Hijos.Add(new NodoArbol<string>("Tesorero"));

            coo.Hijos.Add(new NodoArbol<string>("Jefe Operaciones"));
            coo.Hijos.Add(new NodoArbol<string>("Jefe Logística"));

            return ceo;
        }

        public static NodoArbol<string> CrearArbolSistemaArchivos()
        {
            var raiz = new NodoArbol<string>("/");

            var home = new NodoArbol<string>("home");
            var usr = new NodoArbol<string>("usr");
            var var = new NodoArbol<string>("var");

            raiz.Hijos.Add(home);
            raiz.Hijos.Add(usr);
            raiz.Hijos.Add(var);

            home.Hijos.Add(new NodoArbol<string>("usuario1"));
            home.Hijos.Add(new NodoArbol<string>("usuario2"));

            usr.Hijos.Add(new NodoArbol<string>("bin"));
            usr.Hijos.Add(new NodoArbol<string>("lib"));

            var.Hijos.Add(new NodoArbol<string>("log"));
            var.Hijos.Add(new NodoArbol<string>("tmp"));

            return raiz;
        }
    }

    // ==================== PROGRAMA PRINCIPAL ====================

    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            Console.WriteLine("╔══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║  SISTEMA DE ANÁLISIS DE VUELOS Y GRAFOS                 ║");
            Console.WriteLine("║  Análisis de Estructuras de Datos                        ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════════╝");

            var sistema = new SistemaVuelos();

            // 1. MOSTRAR BASE DE DATOS
            sistema.MostrarTodosLosVuelos();

            // 2. BÚSQUEDA DE VUELOS BARATOS
            Console.WriteLine("\n\n══════════════════════════════════════════════════════════");
            Console.WriteLine(" BÚSQUEDA DE VUELOS BARATOS (< $200)");
            Console.WriteLine("══════════════════════════════════════════════════════════");

            var vuelosBaratos = sistema.BuscarVuelosBaratos(200);
            foreach (var vuelo in vuelosBaratos)
            {
                Console.WriteLine($" {vuelo}");
            }

            // 3. BÚSQUEDA POR RUTA
            Console.WriteLine("\n\n══════════════════════════════════════════════════════════");
            Console.WriteLine("BÚSQUEDA DE VUELOS: Quito → Miami");
            Console.WriteLine("══════════════════════════════════════════════════════════");

            var vuelosRuta = sistema.BuscarVuelosPorRuta("Quito", "Miami");
            foreach (var vuelo in vuelosRuta)
            {
                Console.WriteLine($"  ✈  {vuelo}");
            }

            // 4. MÉTRICAS DE CENTRALIDAD DEL GRAFO DE VUELOS
            var grafoVuelos = sistema.ObtenerGrafoVuelos();
            Visualizador.MostrarMetricasCentralidad(grafoVuelos);

            // 5. EJEMPLO 1: GRAFO DE RED SOCIAL
            var grafoSocial = EjemplosGrafos.CrearGrafoRedSocial();
            Visualizador.DibujarGrafo(grafoSocial, "GRAFO 1: RED SOCIAL");
            Visualizador.MostrarMetricasCentralidad(grafoSocial);

            // 6. EJEMPLO 2: GRAFO DE CARRETERAS
            var grafoCarreteras = EjemplosGrafos.CrearGrafoCarreteras();
            Visualizador.DibujarGrafo(grafoCarreteras, "GRAFO 2: RED DE CARRETERAS");

            // 7. EJEMPLO 1: ÁRBOL ORGANIZACIONAL
            var arbolOrg = EjemplosArboles.CrearArbolOrganizacional();
            Visualizador.DibujarArbol(arbolOrg, "ÁRBOL 1: ESTRUCTURA ORGANIZACIONAL");

            // 8. EJEMPLO 2: ÁRBOL DE SISTEMA DE ARCHIVOS
            var arbolArchivos = EjemplosArboles.CrearArbolSistemaArchivos();
            Visualizador.DibujarArbol(arbolArchivos, "ÁRBOL 2: SISTEMA DE ARCHIVOS");

            // 9. ANÁLISIS DE RENDIMIENTO Y ESTRUCTURAS
            MostrarAnalisisEstructuras();

            Console.WriteLine("\n\n═══════════════════════════════════════════════════════════");
            Console.WriteLine("Presione cualquier tecla para salir...");
            Console.ReadKey();
        }

        static void MostrarAnalisisEstructuras()
        {
            Console.WriteLine("\n\n╔══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║   ANÁLISIS DE ESTRUCTURAS DE DATOS                     ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════════╝");

            Console.WriteLine("\n┌─────────────────────────────────────────────────────────┐");
            Console.WriteLine("│ 1. LISTA (List<Vuelo>) - Base de Datos de Vuelos       │");
            Console.WriteLine("└─────────────────────────────────────────────────────────┘");
            Console.WriteLine(" VENTAJAS:");
            Console.WriteLine("   • Acceso rápido por índice: O(1)");
            Console.WriteLine("   • Búsqueda con LINQ eficiente");
            Console.WriteLine("   • Fácil de ordenar y filtrar");
            Console.WriteLine("   • Inserción al final: O(1) amortizado");
            Console.WriteLine("\n DESVENTAJAS:");
            Console.WriteLine("   • Búsqueda lineal sin índice: O(n)");
            Console.WriteLine("   • Inserción en medio: O(n)");
            Console.WriteLine("   • No optimizada para búsquedas complejas");

            Console.WriteLine("\n┌─────────────────────────────────────────────────────────┐");
            Console.WriteLine("│ 2. GRAFO (Dictionary<Dictionary>) - Red de Vuelos      │");
            Console.WriteLine("└─────────────────────────────────────────────────────────┘");
            Console.WriteLine(" VENTAJAS:");
            Console.WriteLine("   • Representa relaciones complejas");
            Console.WriteLine("   • Acceso a adyacentes: O(1) con Dictionary");
            Console.WriteLine("   • Permite algoritmos de caminos (Dijkstra)");
            Console.WriteLine("   • Cálculo de métricas de centralidad");
            Console.WriteLine("\n DESVENTAJAS:");
            Console.WriteLine("   • Mayor uso de memoria");
            Console.WriteLine("   • Complejidad en implementación");
            Console.WriteLine("   • Algunos algoritmos son O(V²) o O(V³)");

            Console.WriteLine("\n┌─────────────────────────────────────────────────────────┐");
            Console.WriteLine("│ 3. ÁRBOL (NodoArbol) - Jerarquías                       │");
            Console.WriteLine("└─────────────────────────────────────────────────────────┘");
            Console.WriteLine(" VENTAJAS:");
            Console.WriteLine("   • Excelente para datos jerárquicos");
            Console.WriteLine("   • Búsqueda eficiente (BST): O(log n)");
            Console.WriteLine("   • Recorridos naturales (preorden, inorden)");
            Console.WriteLine("   • Representa estructura organizacional");
            Console.WriteLine("\n DESVENTAJAS:");
            Console.WriteLine("   • No eficiente para búsquedas arbitrarias");
            Console.WriteLine("   • Puede desbalancearse (sin AVL/Red-Black)");
            Console.WriteLine("   • Mayor complejidad en operaciones");

            Console.WriteLine("\n┌─────────────────────────────────────────────────────────┐");
            Console.WriteLine("│  COMPLEJIDADES TEMPORALES OBSERVADAS                 │");
            Console.WriteLine("└─────────────────────────────────────────────────────────┘");
            Console.WriteLine("  • Búsqueda en List<Vuelo>:           O(n) - Lineal");
            Console.WriteLine("  • Centralidad de Grado:              O(V + E)");
            Console.WriteLine("  • Centralidad de Cercanía:           O(V² + VE)");
            Console.WriteLine("  • Centralidad de Intermediación:     O(VE + V²)");
            Console.WriteLine("  • Dijkstra:                          O(V²)");
            Console.WriteLine("\n  V = Vértices, E = Aristas");

            Console.WriteLine("\n┌─────────────────────────────────────────────────────────┐");
            Console.WriteLine("│  CONCLUSIÓN                        │");
            Console.WriteLine("└─────────────────────────────────────────────────────────┘");
            Console.WriteLine("Para este sistema de vuelos:");
            Console.WriteLine("  1. List<Vuelo> es adecuada para almacenamiento básico");
            Console.WriteLine("  2. Grafo es ESENCIAL para análisis de rutas");
            Console.WriteLine("  3. Para búsquedas frecuentes, considerar:");
            Console.WriteLine("     • Dictionary<string, List<Vuelo>> (por origen)");
            Console.WriteLine("     • Índices adicionales para consultas rápidas");
            Console.WriteLine("  4. Árbol útil para categorización jerárquica");
        }
    }
}