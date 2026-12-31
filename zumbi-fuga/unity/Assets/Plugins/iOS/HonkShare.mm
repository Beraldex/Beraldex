// Abre a tela de compartilhar do iPhone. Escrito sem teste em aparelho: ver ONLINE.md.
#import <UIKit/UIKit.h>
extern UIViewController* UnityGetGLViewController();
static int honkShareState = 0;

extern "C" void HonkShare(const char* text)
{
    honkShareState = 0;
    NSString* message = [NSString stringWithUTF8String:text];
    UIViewController* root = UnityGetGLViewController();
    UIActivityViewController* sheet = [[UIActivityViewController alloc] initWithActivityItems:@[message] applicationActivities:nil];
    sheet.completionWithItemsHandler = ^(UIActivityType type, BOOL completed, NSArray* items, NSError* error) {
        honkShareState = error ? 4 : completed ? 1 : 3;
    };
    // No iPad a tela precisa de um ponto de partida.
    sheet.popoverPresentationController.sourceView = root.view;
    sheet.popoverPresentationController.sourceRect = CGRectMake(root.view.bounds.size.width / 2, root.view.bounds.size.height / 2, 1, 1);
    [root presentViewController:sheet animated:YES completion:nil];
}

extern "C" int HonkShareState() { return honkShareState; }
