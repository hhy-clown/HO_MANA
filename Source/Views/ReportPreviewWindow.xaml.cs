using System.Windows;
using System.Windows.Documents;
using System.Windows.Controls;

namespace WpfApp5.Views
{
    public partial class ReportPreviewWindow : Window
    {
        private FlowDocument reportDocument;

        public ReportPreviewWindow(FlowDocument document)
        {
            InitializeComponent();

            reportDocument = document;
            ReportViewer.Document = reportDocument;
        }

        private void SavePdf_Click(
            object sender,
            RoutedEventArgs e)
        {
            PrintDialog printDialog = new PrintDialog();

            if (printDialog.ShowDialog() == true)
            {
                IDocumentPaginatorSource paginator =
                    reportDocument;

                printDialog.PrintDocument(
                    paginator.DocumentPaginator,
                    "Отчёт Hotel Manager");
            }
        }
    }
}