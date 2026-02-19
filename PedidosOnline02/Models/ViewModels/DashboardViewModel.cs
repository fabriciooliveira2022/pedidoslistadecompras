namespace PedidosOnline02.Models.ViewModels
{
    public class DashboardViewModel
    {
        public string MesSelecionado { get; set; }

        public int TotalPedidos { get; set; }
        public int TotalProdutos { get; set; }
        public int TotalClientes { get; set; }

        public decimal FaturamentoMes { get; set; }

        public CompraResumo CompraMaisBarata { get; set; }
        public ClienteResumo ClienteTop { get; set; }

        public List<TopProdutoResumo> TopProdutos { get; set; }

        public List<object[]> PedidosDia { get; set; }
        public List<object[]> PedidosMes { get; set; }
        public List<object[]> Pagamentos { get; set; }
    }

    public class CompraResumo
    {
        public decimal Valor { get; set; }
        public string Mes { get; set; }
    }

    public class ClienteResumo
    {
        public string Nome { get; set; }
        public int Compras { get; set; }
        public decimal Valor { get; set; }
    }

    public class TopProdutoResumo
    {
        public string Nome { get; set; }
        public int Quantidade { get; set; }
        public decimal Valor { get; set; }
    }
}
