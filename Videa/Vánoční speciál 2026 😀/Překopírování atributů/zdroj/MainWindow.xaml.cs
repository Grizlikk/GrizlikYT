using Microsoft.Win32;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace CopyAttributes
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary>
    public partial class MainWindow : Window
    {
        private CopyAttributesSettings copyAttributesSettings = new CopyAttributesSettings();
        private CopyFoldersPathsSettings copyFoldersPathsSettings;
        private CopyFilesPathsSetting copyFilesPathsSetting;

        private List<AttributeCopyItem> copyItemsFolder = new List<AttributeCopyItem>();
        private List<AttributeCopyItem> copyItemsFiles = new List<AttributeCopyItem>();
        private List<AttributeCopyItem> CurrentCopyItems { get { return (CopyFileAttributesButton.IsEnabled) ? copyItemsFolder : copyItemsFiles; } }

        private Task matchCopyItemsFolderTask = Task.CompletedTask;
        private CancellationTokenSource matchCopyItemsFolderTaskCancelation = new CancellationTokenSource();
        private Task matchCopyItemsFilesTask = Task.CompletedTask;
        private CancellationTokenSource matchCopyItemsFilesTaskCancelation = new CancellationTokenSource();

        public MainWindow()
        {
            InitializeComponent();

            copyFoldersPathsSettings = new CopyFoldersPathsSettings(UpdateCopyItemsFromFolders, UpdateCopyItemsFromFolders, UpdateCopyItemsFromFolders);
            copyFilesPathsSetting = new CopyFilesPathsSetting(UpdateCopyItemsFromFiles);

            DataContext = new
            {
                attributesSettings = copyAttributesSettings,
                folderPathsSettings = copyFoldersPathsSettings,
                filesPathsSettings = copyFilesPathsSetting
            };

            CopyFolderAttributesButton_Click(this, new RoutedEventArgs());
        }

        private void RefreshFilesListView() { SelectedFilesListView.ItemsSource = CurrentCopyItems; }

        private void CopyFileAttributesButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleAttributesCopyOptions(false);
        }
        private void CopyFolderAttributesButton_Click(object sender, RoutedEventArgs e)
        {
            ToggleAttributesCopyOptions(true);
        }

        /// <summary>
        /// Toggle attributes copy options settings based on user input
        /// </summary>
        /// <param name="copyFolderAttributesEnabled">True if copy folders attributes options should be visible, False otherwise</param>
        private void ToggleAttributesCopyOptions(bool copyFolderAttributesEnabled)
        {
            CopyFolderAttributesButton.IsEnabled = !copyFolderAttributesEnabled;
            CopyFileAttributesButton.IsEnabled = copyFolderAttributesEnabled;

            SelectFolderPathsGrid.Visibility = (copyFolderAttributesEnabled) ? Visibility.Visible : Visibility.Hidden;
            SelectFilePathsGrid.Visibility = (copyFolderAttributesEnabled) ? Visibility.Hidden : Visibility.Visible;

            RefreshFilesListView();
        }

        private static double DiceCoefficient(string strA, string strB)
        {
            HashSet<string> setA = new HashSet<string>();
            HashSet<string> setB = new HashSet<string>();

            for (int i = 0; i < strA.Length - 1; ++i) setA.Add(strA.Substring(i, 2));

            for (int i = 0; i < strB.Length - 1; ++i) setB.Add(strB.Substring(i, 2));

            HashSet<string> intersection = new HashSet<string>(setA);
            intersection.IntersectWith(setB);

            return (2.0 * intersection.Count) / (setA.Count + setB.Count);
        }

        /// <summary>
        /// Calculates the position of the largest value in an array from a list of allowed positions
        /// </summary>
        /// <param name="array">The array (row) in which the largest value will be searched</param>
        /// <param name="allowedColumnIndexes">Indexes to check for the largest value</param>
        /// <returns>Index (column) from <paramref name="allowedColumnIndexes"/> at which the <paramref name="array"/> has the largest value</returns>
        private static int MaxValueRowIndex(double[] array, List<int> allowedColumnIndexes)
        {
            if (array.Length == 0) return 0;

            int maxIndex = allowedColumnIndexes.First();
            for (int i = 1; i < allowedColumnIndexes.Count; i++)
            {
                if (array[allowedColumnIndexes[i]] > array[maxIndex])
                {
                    maxIndex = allowedColumnIndexes[i];
                }
            }

            return maxIndex;
        }

        /// <summary>
        /// Calculates the position of the largest value in a selected column of a 2D array from a list of allowed positions
        /// </summary>
        /// <param name="array">2D array in which the largest value will be searched/param>
        /// <param name="columnIndex">Index of a column in which the largest value will be searched</param>
        /// <param name="allowedRowIndexes">Indexes of rows to check for the largest values</param>
        /// <returns>Index (row) from <paramref name="allowedRowIndexes"/> at which the column with <paramref name="columnIndex"/> of the <paramref name="array"/> has the largest value</returns>
        private static int MaxValueColumnIndex(double[][] array, int columnIndex, List<int> allowedRowIndexes)
        {
            if (array.Length == 0) return 0;

            int maxIndex = allowedRowIndexes.First();
            for (int i = 1; i < allowedRowIndexes.Count; i++)
            {
                if (array[allowedRowIndexes[i]][columnIndex] > array[maxIndex][columnIndex])
                {
                    maxIndex = allowedRowIndexes[i];
                }
            }

            return maxIndex;
        }

        private List<AttributeCopyItem> GeneratePairsForCopyingAttributes(List<FileInfo> sourceFiles, List<FileInfo> destinationFiles, CancellationToken? ct = null)
        {
            List<AttributeCopyItem> attributeCopyItemsList = new List<AttributeCopyItem>();

            // Files with the same name
            for (int i = 0; i < sourceFiles.Count; i++)
            {
                for (int j = 0; j < destinationFiles.Count; j++)
                {
                    if (string.Compare(sourceFiles[i].Name, destinationFiles[j].Name, true) == 0)
                    {
                        attributeCopyItemsList.Add(new AttributeCopyItem(sourceFiles[i].FullName, destinationFiles[j].FullName));
                        sourceFiles.RemoveAt(i);
                        destinationFiles.RemoveAt(j);
                        i--;
                        break;
                    }
                }
                ct?.ThrowIfCancellationRequested();
            }

            if (sourceFiles.Count == 0 || destinationFiles.Count == 0) return attributeCopyItemsList;

            // Highest simmilarity between file names
            double[][] diceCoefficients = new double[sourceFiles.Count][];
            for (int i = 0; i < diceCoefficients.Length; i++)
            {
                diceCoefficients[i] = new double[destinationFiles.Count];
                for (int j = 0; j < diceCoefficients[i].Length; j++)
                {
                    diceCoefficients[i][j] = DiceCoefficient(sourceFiles[i].Name, destinationFiles[j].Name);
                    ct?.ThrowIfCancellationRequested();
                }
            }

            List<int> unresolvedSourceFileIndexes = Enumerable.Range(0, sourceFiles.Count).ToList();
            List<int> unresolvedDestinationFileIndexes = Enumerable.Range(0, destinationFiles.Count).ToList();

            int previousSourceFilesLenght;
            do
            {
                previousSourceFilesLenght = unresolvedSourceFileIndexes.Count;
                for (int i = 0; i < unresolvedSourceFileIndexes.Count; i++)
                {
                    if (unresolvedDestinationFileIndexes.Count == 0) break;
                    int bestMatchRowIndex = MaxValueRowIndex(diceCoefficients[unresolvedSourceFileIndexes[i]], unresolvedDestinationFileIndexes);
                    int bestMatchColumnIndex = MaxValueColumnIndex(diceCoefficients, bestMatchRowIndex, unresolvedSourceFileIndexes);
                    if (bestMatchColumnIndex == unresolvedSourceFileIndexes[i])
                    {
                        attributeCopyItemsList.Add(new AttributeCopyItem(sourceFiles[bestMatchColumnIndex].FullName, destinationFiles[bestMatchRowIndex].FullName));
                        unresolvedSourceFileIndexes.Remove(bestMatchColumnIndex);
                        unresolvedDestinationFileIndexes.Remove(bestMatchRowIndex);
                        i--;
                    }
                    ct?.ThrowIfCancellationRequested();
                }
            } while (previousSourceFilesLenght > unresolvedSourceFileIndexes.Count);

            return attributeCopyItemsList;
        }

        private async Task MatchFilesFromFolders(CancellationToken? ct = null)
        {
            DirectoryInfo sourceDirectory = new DirectoryInfo(copyFoldersPathsSettings.SourcePath);
            if (!sourceDirectory.Exists) return;
            DirectoryInfo destinationDirectory = new DirectoryInfo(copyFoldersPathsSettings.TargetPath);
            if (!destinationDirectory.Exists) return;

            EnumerationOptions enumerationOptions = new EnumerationOptions()
            {
                IgnoreInaccessible = true,
                RecurseSubdirectories = copyFoldersPathsSettings.IncludeSubfolders,
                AttributesToSkip = 0
            };

            List<AttributeCopyItem> attributeCopyItemsList = new List<AttributeCopyItem>();

            await Task.Run(() =>
            {
                try
                {
                    List<FileInfo> sourceFiles = Directory.EnumerateFiles(sourceDirectory.FullName, "*", enumerationOptions).Select(x => { ct?.ThrowIfCancellationRequested(); return new FileInfo(x); }).ToList();
                    List<FileInfo> destinationFiles = Directory.EnumerateFiles(destinationDirectory.FullName, "*", enumerationOptions).Select(x => { ct?.ThrowIfCancellationRequested(); return new FileInfo(x); }).ToList();

                    attributeCopyItemsList = GeneratePairsForCopyingAttributes(sourceFiles, destinationFiles, ct);
                    attributeCopyItemsList.Sort((x, y) => string.Compare(x.Source, y.Source));
                }
                catch (OperationCanceledException) { return; }
            });

            if (ct?.IsCancellationRequested == true) return;
            copyItemsFolder = attributeCopyItemsList;
            RefreshFilesListView();

        }
        private void UpdateCopyItemsFromFolders()
        {
            copyItemsFolder = new List<AttributeCopyItem>();
            RefreshFilesListView();

            if (!matchCopyItemsFolderTask.IsCompleted)
            {
                matchCopyItemsFolderTaskCancelation.Cancel();
            }

            matchCopyItemsFolderTaskCancelation = new CancellationTokenSource();
            matchCopyItemsFolderTask = MatchFilesFromFolders(matchCopyItemsFolderTaskCancelation.Token);
        }

        private async Task MatchFilesFromFileSelection(CancellationToken? ct = null)
        {
            List<AttributeCopyItem> attributeCopyItemsList = new List<AttributeCopyItem>();

            await Task.Run(() =>
            {
                try
                {
                    List<FileInfo> sourceFiles = copyFilesPathsSetting.SourceFiles.Where(x => !string.IsNullOrEmpty(x)).Select(x => new FileInfo(x)).ToList();
                    ct?.ThrowIfCancellationRequested();
                    List<FileInfo> destinationFiles = copyFilesPathsSetting.DestinationFiles.Where(x => !string.IsNullOrEmpty(x)).Select(x => new FileInfo(x)).ToList();

                    attributeCopyItemsList = GeneratePairsForCopyingAttributes(sourceFiles, destinationFiles, ct);
                    attributeCopyItemsList.Sort((x, y) => string.Compare(x.Source, y.Source));
                }
                catch (OperationCanceledException) { return; }
            });

            if (ct?.IsCancellationRequested == true) return;
            copyItemsFiles = attributeCopyItemsList;
            RefreshFilesListView();
        }
        private void UpdateCopyItemsFromFiles()
        {
            copyItemsFiles = new List<AttributeCopyItem>();
            RefreshFilesListView();

            if (!matchCopyItemsFilesTask.IsCompleted)
            {
                matchCopyItemsFilesTaskCancelation.Cancel();
            }

            matchCopyItemsFilesTaskCancelation = new CancellationTokenSource();
            matchCopyItemsFilesTask = MatchFilesFromFileSelection(matchCopyItemsFilesTaskCancelation.Token);
        }

        private void SelectSourcePathButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFolderDialog openFolderDialog = new OpenFolderDialog();
            if (openFolderDialog.ShowDialog() != true) return;

            copyFoldersPathsSettings.SourcePath = openFolderDialog.FolderName;
        }
        private void SelectDestinationPathButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFolderDialog openFolderDialog = new OpenFolderDialog();
            if (openFolderDialog.ShowDialog() != true) return;

            copyFoldersPathsSettings.TargetPath = openFolderDialog.FolderName;
        }


        private void SelectSourceFilesButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Multiselect = true;
            if (openFileDialog.ShowDialog() != true) return;

            foreach (string file in openFileDialog.FileNames)
            {
                copyFilesPathsSetting.AddSourceFile(file);
            }
        }
        private void SourceFilesUpButton_Click(object sender, RoutedEventArgs e) { copyFilesPathsSetting.SourceFilesIndex++; }
        private void SourceFilesDownButton_Click(object sender, RoutedEventArgs e) { copyFilesPathsSetting.SourceFilesIndex--; }
        private void SourceFilesDeleteButton_Click(object sender, RoutedEventArgs e) { copyFilesPathsSetting.RemoveSourceFile(copyFilesPathsSetting.SourceFilesIndex); }

        private void SelectDestinationFilesButton_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Multiselect = true;
            if (openFileDialog.ShowDialog() != true) return;

            foreach (string file in openFileDialog.FileNames)
            {
                copyFilesPathsSetting.AddDestinationFile(file);
            }
        }
        private void DestinationFilesUpButton_Click(object sender, RoutedEventArgs e) { copyFilesPathsSetting.DestinationFilesIndex++; }
        private void DestinationFilesDownButton_Click(object sender, RoutedEventArgs e) { copyFilesPathsSetting.DestinationFilesIndex--; }
        private void DestinationFilesDeleteButton_Click(object sender, RoutedEventArgs e) { copyFilesPathsSetting.RemoveDestinationFile(copyFilesPathsSetting.DestinationFilesIndex); }


        private void CopyFilesAttributesItem_MouseInteraction(object sender, MouseButtonEventArgs e)
        {
            StackPanel stackPanelSender = (StackPanel)sender;
            AttributeCopyItem attributeCopyItem = (AttributeCopyItem)stackPanelSender.DataContext;
            attributeCopyItem.Copy = !attributeCopyItem.Copy;
        }
        private void CopyFilesAttributesItem_MouseInteraction(object sender, MouseEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                StackPanel stackPanelSender = (StackPanel)sender;
                AttributeCopyItem attributeCopyItem = (AttributeCopyItem)stackPanelSender.DataContext;
                attributeCopyItem.Copy = !attributeCopyItem.Copy;
            }
        }

        private async void CopyAttributesButton_Click(object sender, RoutedEventArgs e)
        {
            if (MessageBox.Show("Opravdu chcete překopírovat atributy vybraných souborů?", "Potvrzení překopírování atributů", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;

            CopyAttributesSettings attributesToCopy = copyAttributesSettings.Clone();
            if (!(attributesToCopy.CopyCreationTime || attributesToCopy.CopyLastWriteTime || attributesToCopy.CopyLastAccessTime || attributesToCopy.CopyReadOnlyAttribute || attributesToCopy.CopyHiddenAttribute || attributesToCopy.CopySystemAttribute)) return;

            AttributeCopyItem[] filesToCopy = CurrentCopyItems.Where(x => x.Copy).ToArray();

            await Task.Run(() =>
            {
                uint totalFiles = 0;
                foreach (AttributeCopyItem currentItem in filesToCopy)
                {
                    FileInfo original = new FileInfo(currentItem.Source);
                    FileInfo target = new FileInfo(currentItem.Target);
                    if (!original.Exists || !target.Exists) continue;

                    if (attributesToCopy.CopyCreationTime) { target.CreationTime = original.CreationTime; }
                    if (attributesToCopy.CopyLastWriteTime) { target.LastWriteTime = original.LastWriteTime; }
                    if (attributesToCopy.CopyLastAccessTime) { target.LastAccessTime = original.LastAccessTime; }
                    if (attributesToCopy.CopyReadOnlyAttribute) { target.IsReadOnly = original.IsReadOnly; }
                    if (attributesToCopy.CopyHiddenAttribute) { target.Attributes &= ~FileAttributes.Hidden; target.Attributes |= original.Attributes & FileAttributes.Hidden; }
                    if (attributesToCopy.CopySystemAttribute) { target.Attributes &= ~FileAttributes.System; target.Attributes |= original.Attributes & FileAttributes.System; }
                    totalFiles++;
                }

                MessageBox.Show($"Atributy {totalFiles} soubor{((totalFiles == 1) ? 'u' : 'ů')} byly úspěšně překopírovány", "Atributy překopírovány", MessageBoxButton.OK, MessageBoxImage.Information);
            });
        }
    }

    public class AttributeCopyItem : INotifyPropertyChanged
    {
        public string Source { get; set; }
        public string Target { get; set; }
        private bool copy;

        public bool Copy
        {
            get { return copy; }
            set
            {
                if (copy != value)
                {
                    copy = value;
                    NotifyPropertyChanged(nameof(Copy));
                }
            }
        }

        public AttributeCopyItem(string source, string target, bool copy = true)
        {
            Source = source;
            Target = target;
            Copy = copy;
        }


        public event PropertyChangedEventHandler? PropertyChanged;
        public void NotifyPropertyChanged(string propertyName)
        {
            if (PropertyChanged != null)
            {
                PropertyChanged(this, new PropertyChangedEventArgs(propertyName));
            }
        }
    }
    class MyScrollViewer : ScrollViewer
    {
        protected override void OnPreviewMouseWheel(MouseWheelEventArgs e)
        {
            base.OnPreviewMouseWheel(e);
            if (!e.Handled)
            {
                e.Handled = true;
                this.RaiseEvent(new MouseWheelEventArgs(e.MouseDevice, e.Timestamp, e.Delta)
                {
                    RoutedEvent = UIElement.MouseWheelEvent,
                    Source = this
                });
            }
        }
    }
}