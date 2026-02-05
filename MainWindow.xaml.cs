using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using CSharpDesktopLLMChatBot.Services;
using Microsoft.SemanticKernel.ChatCompletion;
using Microsoft.Extensions.DependencyInjection;

namespace CSharpDesktopLLMChatBot;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    public ObservableCollection<ChatMessageViewModel> Messages { get; } = new();

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;
    }

    private async void SendButton_OnClick(object sender, RoutedEventArgs e)
    {
        await SendMessageAsync();
    }

    private async void UserInputTextBox_OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.None)
        {
            e.Handled = true;
            await SendMessageAsync();
        }
    }

    private async Task SendMessageAsync()
    {
        var text = UserInputTextBox.Text?.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        var provider = GetSelectedProvider();
        var model = ModelTextBox.Text?.Trim();
        var openAiKey = OpenAIApiKeyBox.Password;
        var ollamaEndpoint = OllamaEndpointTextBox.Text?.Trim();

        Messages.Add(new ChatMessageViewModel("Sen", text, isUser: true));
        UserInputTextBox.Clear();

        try
        {
            IsEnabled = false;

            var kernel = ChatKernelFactory.CreateKernel(
                provider,
                modelId: string.IsNullOrWhiteSpace(model) ? GetDefaultModel(provider) : model!,
                openAIApiKey: openAiKey,
                ollamaEndpoint: ollamaEndpoint);

            var chatService = kernel.GetRequiredService<IChatCompletionService>();

            var history = new ChatHistory();
            foreach (var msg in Messages)
            {
                if (msg.IsUser)
                {
                    history.AddUserMessage(msg.Text);
                }
                else
                {
                    history.AddAssistantMessage(msg.Text);
                }
            }

            var response = await chatService.GetChatMessageContentAsync(history);
            var assistantText = response.Content ?? string.Empty;

            Messages.Add(new ChatMessageViewModel("Asistan", assistantText, isUser: false));
        }
        catch (Exception ex)
        {
            Messages.Add(new ChatMessageViewModel("Hata", ex.Message, isUser: false));
        }
        finally
        {
            IsEnabled = true;
        }
    }

    private static string GetDefaultModel(ChatProvider provider) =>
        provider switch
        {
            ChatProvider.OpenAI => "gpt-4.1-mini",
            ChatProvider.Ollama => "llama3.1",
            _ => "gpt-4.1-mini"
        };

    private ChatProvider GetSelectedProvider()
    {
        var tag = (ProviderComboBox.SelectedItem as System.Windows.Controls.ComboBoxItem)?.Tag?.ToString();

        return tag switch
        {
            "Ollama" => ChatProvider.Ollama,
            _ => ChatProvider.OpenAI
        };
    }
}

public sealed class ChatMessageViewModel
{
    public ChatMessageViewModel(string sender, string text, bool isUser)
    {
        Sender = sender;
        Text = text;
        IsUser = isUser;
    }

    public string Sender { get; }
    public string Text { get; }
    public bool IsUser { get; }
}
