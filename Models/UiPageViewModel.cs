using System.Data;

namespace DoAnPTTK_QuanLiNhaThuoc.Models
{
    public class UiPageViewModel
    {
        public string Title { get; set; }
        public string Description { get; set; }
        public string Breadcrumb { get; set; }
        public string SearchHint { get; set; }
        public string EmptyMessage { get; set; }
        public DataTable Data { get; set; }
        public DataTable SecondaryData { get; set; }
        public DataTable ChartData { get; set; }
        public string[] MetricLabels { get; set; }
        public object[] MetricValues { get; set; }
    }
}
