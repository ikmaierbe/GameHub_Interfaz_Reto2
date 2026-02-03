using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Diagnostics;
using LiveCharts; // Para las gráficas
using LiveCharts.Wpf; // Para las gráficas
using Npgsql; // Para conexión con PostgreSQL

namespace GameHubWPF
{
    /*
    ---------------------------------
                CLASES 
    ---------------------------------
    */

    // Clase para los jugadores
    public class Jugador
    {
        public int Id { get; set; }
        public string Nombre { get; set; }
        public string Email { get; set; }
        public int Puntuacion { get; set; }
    }

    // Clase para las partidas
    public class Partida
    {
        public int Id { get; set; }
        public string Fecha { get; set; }
        public int Resultado { get; set; }
        public int Duracion { get; set; }
    }

    // Clase para la gráfica del de historial de partidas
    public class DatosGraficaHistorial
    {
        public string NombreJugador { get; set; }
        public string FechaPartida { get; set; }
        public int Puntuacion { get; set; }
    }

    /*
    ---------------------------------
              MAIN WINDOW 
    ---------------------------------
    */
    public partial class MainWindow : Window
    {
        // Datos para la conexión con la BBDD
        string connectionString = $"Host=35.171.209.196;Port=5432;Username=postgres;Password=reto;Database=juegodb";

        // Listas para guardar todos los jugadores y todas la partidas
        List<Jugador> todosLosJugadores = new List<Jugador>();
        List<Partida> todasLasPartidas = new List<Partida>();

        // Se ejecuta cada vez que ejecutamos la aplicación
        public MainWindow()
        {
            InitializeComponent();
            // Llamada a las funciones que hemos creado
            CargarDatos(); // Carga DataGrids (jugadores y partidas)
            CargarPodium(); // Carga Top 3 (texto de nombres y puntuaciones del podium)
            CargarGrafica(); // Carga Gráfica Pastel (Top 7)
            CargarGraficaPartidas(); // Carga Gráfica historial de todas las partidas
        }

        /*
        ---------------------------------
          1. CARGAR DATOS DEL DATAGRID
        ---------------------------------
        */
        private void CargarDatos()
        {
            // Intentar conexión con BBDD
            try
            {
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    // JUGADORES
                    var listaJugadores = new List<Jugador>();
                    // Consulta
                    string consultaJugador = "SELECT id, nombre, email FROM jugador";

                    // Ejecutar la consulta
                    using (var cmd = new NpgsqlCommand(consultaJugador, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        // Leer los datos
                        while (reader.Read())
                        {
                            // Añadirlos a la lista de Jugador
                            listaJugadores.Add(new Jugador
                            {
                                Id = reader.GetInt32(0),
                                Nombre = reader.GetString(1),
                                Email = reader.GetString(2)
                            });
                        }
                    }

                    // PARTIDAS
                    var listaPartidas = new List<Partida>();
                    // Consulta
                    string consultaPartida = "SELECT id, fecha, duracion FROM partida";

                    // Ejecutar la consulta
                    using (var cmd = new NpgsqlCommand(consultaPartida, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        // Leer los datos
                        while (reader.Read())
                        {
                            // Añadirlos a la lista
                            listaPartidas.Add(new Partida
                            {
                                Id = reader.GetInt32(0),
                                Fecha = reader.GetDateTime(1).AddHours(1).ToString("dd/MM/yyyy HH:mm"),
                                Duracion = reader.GetInt32(2)
                            });
                        }
                    }

                    // JUGADOR_PARTIDA
                    // Consulta
                    string consultaJP = "SELECT partida_id, SUM(score) as total_puntuacion FROM jugador_partida GROUP BY partida_id;";
                    
                    // Ejecutar consulta
                    using (var cmd = new NpgsqlCommand(consultaJP, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        // Leer los datos obtenidos de la consulta
                        while (reader.Read())
                        {
                            // Guardar los datos
                            int idLeido = reader.GetInt32(0);
                            int totalPuntos = reader.GetInt32(1);

                            var partidaExiste = listaPartidas.FirstOrDefault(p => p.Id == idLeido);
                            // Si la partida existe, lo guarda en resultado
                            if (partidaExiste != null)
                            {
                                partidaExiste.Resultado = totalPuntos;
                            }
                            // Si no, añade una nueva partida a la lista
                            else
                            {
                                listaPartidas.Add(new Partida
                                {
                                    Id = idLeido,
                                    Resultado = totalPuntos
                                });
                            }
                        }
                    }

                    // PUNTUACIÓN TOTAL JUGADORES
                    // Consulta
                    string consultaPuntos = @"SELECT j.id, SUM(jp.score) 
                                              FROM jugador j 
                                              JOIN jugador_partida jp ON j.id = jp.jugador_id 
                                              GROUP BY j.id";
                    // Ejecuta la consulta
                    using (var cmd = new NpgsqlCommand(consultaPuntos, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            // Guarda los datos
                            int idJugadorBD = reader.GetInt32(0);
                            int totalPuntos = (int)reader.GetInt64(1);

                            var jugadorEncontrado = listaJugadores.FirstOrDefault(x => x.Id == idJugadorBD);
                            // Si el jugdor existe, guarda su puntuación
                            if (jugadorEncontrado != null)
                            {
                                jugadorEncontrado.Puntuacion = totalPuntos;
                            }
                        }
                    }

                    // Actualiza los DataGrid
                    dgJugadores.Items.Refresh();
                    dgPartidas.Items.Refresh();

                    // Necesario porque tenemos otra lista de los datos filtrados 
                    todosLosJugadores = listaJugadores;
                    todasLasPartidas = listaPartidas;

                    dgJugadores.ItemsSource = listaJugadores;
                    dgPartidas.ItemsSource = listaPartidas;
                }
            }
            // Si no consigue conectarse: error
            catch (Exception ex)
            {
                MessageBox.Show("Error al conectar con AWS: " + ex.Message);
            }
        }

        /*
        ---------------------------------
           2. CARGAR DATOS DEL PODIUM 
        ---------------------------------
        */
        private void CargarPodium()
        {
            // Intenta conectarse a la BBDD
            try
            {
                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    string consulta = @"SELECT j.nombre, SUM(jp.score) 
                                        FROM jugador j 
                                        JOIN jugador_partida jp ON j.id = jp.jugador_id 
                                        GROUP BY j.nombre 
                                        ORDER BY SUM(jp.score) DESC 
                                        LIMIT 3";

                    using (var cmd = new NpgsqlCommand(consulta, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        // Variable para determinar en qué posición del podium introducir los datos
                        int posicion = 1;
                        while (reader.Read())
                        {
                            // Guarda el nombre y los puntos de los 3 primeros jugadores
                            string nombre = reader.GetString(0);
                            int puntos = Convert.ToInt32(reader.GetValue(1));

                            // Los muestra en cada posición del podium
                            if (posicion == 1)
                            {
                                txtGanador1.Text = nombre;
                                txtPuntosGanador1.Text = $"Puntos: {puntos}";
                            }
                            else if (posicion == 2)
                            {
                                txtGanador2.Text = nombre;
                                txtPuntosGanador2.Text = $"Puntos: {puntos}";
                            }
                            else if (posicion == 3)
                            {
                                txtGanador3.Text = nombre;
                                txtPuntosGanador3.Text = $"Puntos: {puntos}";
                            }
                            // +1 a posición para modificar el siguiente
                            posicion++;
                        }
                    }
                }
            }
            // Si no puede conectarse: error
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar Podium: " + ex.Message);
            }
        }

        /*
        -------------------------------------------
          3. CARGAR DATOS DE LA GRÁFICA (top 7) 
        -------------------------------------------
        */
        private void CargarGrafica()
        {
            try
            {
                // Guardar datos de la gráfica tipo pastel
                SeriesCollection series = new SeriesCollection();

                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();
                    // Consulta para obtener el nombre y la puntuación de los 7 mejores jugadores
                    string consulta = @"SELECT j.nombre, SUM(jp.score) as total
                                        FROM jugador j
                                        JOIN jugador_partida jp ON j.id = jp.jugador_id
                                        GROUP BY j.nombre
                                        ORDER BY total DESC
                                        LIMIT 7";

                    using (var cmd = new NpgsqlCommand(consulta, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            // Guarda el nombre y la puntuación
                            string nombre = reader.GetString(0);
                            int puntos = Convert.ToInt32(reader.GetValue(1));

                            // Los añade a la gráfica
                            series.Add(new PieSeries
                            {
                                Title = nombre,
                                Values = new ChartValues<int> { puntos },
                                DataLabels = false,
                                LabelPoint = point => point.Y.ToString() // El valor del eje Y como Label
                            });
                        }
                    }
                }
                // Lo guarda en el XAML
                graficaPuntos.Series = series;
            }
            // Si hay error de conexión: error
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar gráfica: " + ex.Message);
            }
        }

        /*
        ----------------------------------------------
          4. CARGAR DATOS DEL HISTORIAL DE PARTIDAS 
        ----------------------------------------------
        */
        private void CargarGraficaPartidas()
        {
            try
            {
                // Lista de la clase DatosGraficaHistorial
                var listaDatos = new List<DatosGraficaHistorial>();

                using (var conn = new NpgsqlConnection(connectionString))
                {
                    conn.Open();

                    // Consulta unificada ordenada por fecha ascendente
                    string consulta = @"
                        SELECT j.nombre, p.fecha, jp.score
                        FROM jugador j
                        JOIN jugador_partida jp ON j.id = jp.jugador_id
                        JOIN partida p ON p.id = jp.partida_id
                        ORDER BY p.fecha ASC";

                    using (var cmd = new NpgsqlCommand(consulta, conn))
                    using (var reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            // Añade los datos a la lista
                            listaDatos.Add(new DatosGraficaHistorial
                            {
                                NombreJugador = reader.GetString(0),
                                FechaPartida = reader.GetDateTime(1).ToString("dd/MM/yyyy HH:mm"), // Definimos estilo de la fecha
                                Puntuacion = reader.GetInt32(2)
                            });
                        }
                    }
                }

                // Fechas únicas en el eje X 
                var fechasUnicas = listaDatos
                                    .Select(d => d.FechaPartida)
                                    .Distinct()
                                    .ToList();

                ejeX.Labels = fechasUnicas;

                // SeriesCollection para guardar los datos de la gráfica
                var seriesCollection = new SeriesCollection();
                // Agrupamos los datos por jugadores
                var gruposJugadores = listaDatos.GroupBy(d => d.NombreJugador);

                // Por cada jugador
                foreach (var grupo in gruposJugadores)
                {
                    // Guardamos el nombre y los valores
                    string nombreJugador = grupo.Key;
                    var valores = new ChartValues<double>();

                    // Por cada juego
                    foreach (var fecha in fechasUnicas)
                    {
                        var partidaEnEsaFecha = grupo.FirstOrDefault(d => d.FechaPartida == fecha);

                        // Si la fecha existe
                        if (partidaEnEsaFecha != null)
                        {
                            // Añadimos la puntuación de esa partida
                            valores.Add(partidaEnEsaFecha.Puntuacion);
                        }
                        // Si no existe
                        else
                        {
                            // Asignamos la puntuación a 0
                            valores.Add(0);
                        }
                    }

                    // Creamos el gráfico con sus valores
                    seriesCollection.Add(new LineSeries
                    {
                        Title = nombreJugador,
                        Values = valores,
                        PointGeometrySize = 10,
                        LineSmoothness = 0 // Líneas rectar (1 para líneas más suaves)
                    });
                }

                // Asignamos los datos al XAML
                graficaPartidas.Series = seriesCollection;

            }
            // Si hay error de conexión con la BBDD: mostrar mensaje
            catch (Exception ex)
            {
                MessageBox.Show("Error al cargar la gráfica de historial: " + ex.Message);
            }
        }

        /*
        -------------------------------------------
                    EVENTOS Y FILTRADO 
        -------------------------------------------
        */
        private void dgJugadores_SelectionChanged(object sender, SelectionChangedEventArgs e) { }

        // Para filtrar jugadores
        private void txtBuscadorJugadores_TextChanged(object sender, TextChangedEventArgs e)
        {
            // Guarda el texto que escribe el usuario
            string txtBusqueda = txtBuscadorJugadores.Text.ToLower();

            // Filta la lista a mostrar
            var listaFiltrada = todosLosJugadores.Where(jugador =>
                jugador.Id.ToString().Contains(txtBusqueda) ||
                jugador.Nombre.ToLower().Contains(txtBusqueda) ||
                jugador.Email.ToLower().Contains(txtBusqueda) ||
                jugador.Puntuacion.ToString().Contains(txtBusqueda)
            ).ToList();

            // Define la procedencia de datos del XAML
            dgJugadores.ItemsSource = listaFiltrada;
        }

        // FILTAR PARTIDAS
        // Al modificar el texto de cada atributo, llama a la función de "aplicarFiltros"
        private void txtBuscadorId_TextChanged(object sender, TextChangedEventArgs e)
        {
            aplicarFiltros();
        }
        private void txtBuscadorDuracion_TextChanged(object sender, TextChangedEventArgs e)
        {
            aplicarFiltros();
        }
        private void txtBuscadorResultado_TextChanged(object sender, TextChangedEventArgs e)
        {
            aplicarFiltros();
        }
        private void dateBuscador_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            aplicarFiltros();
        }

        // Función para filtrar el DataGrid de las partidas
        private void aplicarFiltros()
        {
            string fechaBusqueda = "";

            // Si ha seleccionado una fecha
            if (dateBuscador.SelectedDate.HasValue)
            {
                // Lo guardamos en la variable con un estilo definido (para que coincida con el de la BBDD)
                fechaBusqueda = dateBuscador.SelectedDate.Value.ToString("dd/MM/yyyy");
            }

            // Guardamos los textos que ha escrito el usuario
            string txtBusquedaId = txtBuscadorId.Text.ToLower();
            string txtBusquedaDuracion = txtBuscadorDuracion.Text.ToLower();
            string txtBusquedaResultado = txtBuscadorResultado.Text.ToLower();

            // Filtramos la lista y lo guardamos en una variable
            var listaFiltrada = todasLasPartidas.Where(partida =>
            {
                return partida.Id.ToString().Contains(txtBusquedaId) &&
                       partida.Duracion.ToString().Contains(txtBusquedaDuracion) &&
                       partida.Resultado.ToString().Contains(txtBusquedaResultado) &&
                       (fechaBusqueda == "" || partida.Fecha.Contains(fechaBusqueda));
            }).ToList();

            // Asignamos procedencia de datos del DataGrid
            dgPartidas.ItemsSource = listaFiltrada;
        }

        /*
        -------------------------------------------
                    EXPORTAR INFORMES 
        -------------------------------------------
        */
        private void btnExportar_Click(object sender, RoutedEventArgs e)
        {
            // Abre la carpeta de Drive donde están todos los informes
            Process.Start("https://drive.google.com/drive/folders/1-NtLqEP23l9kXgaNb0zWiT_JgE_JW70w?usp=sharing");
        }

        /*
        ----------------------------
                    AYUDA 
        ----------------------------
        */
        private void btnAyuda_Click(object sender, RoutedEventArgs e)
        {
            // Guardamos la ruta hasta el proyecto
            string rutaBase = AppDomain.CurrentDomain.BaseDirectory;
            // Definimos la ruta empezando desde el proyecto
            string rutaArchivo = System.IO.Path.Combine(rutaBase, "Documentos", "Ayuda_Inferfaz-GameHub.pdf");
            
            // Si el archivo exite 
            if (System.IO.File.Exists(rutaArchivo))
            {
                // Abrimos el archivo de ayuda
                var pInfo = new ProcessStartInfo(rutaArchivo) { UseShellExecute = true };
                Process.Start(pInfo);
            }
            // Si no, error
            else
            {
                MessageBox.Show("Error: No encuentro el archivo en esta ruta:" + rutaArchivo);
            }
        }
    }
}