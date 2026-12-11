using Sheet_viewer.Presentation.ViewModels;

namespace Sheet_viewer.Views
{
    public sealed partial class Sheet_viewerView
    {
        public Sheet_viewerView(Sheet_viewerViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}