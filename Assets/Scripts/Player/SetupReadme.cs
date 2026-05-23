namespace Sub5Hell.Player
{
    public static class SetupReadme
    {
        /*
        Anjinho 8-direction setup:

        1. Import Anjinho_spritesheet.png into the Assets folder.
           Expected grid: 8 rows x 7 columns. Column 0 is idle, columns 1-6 are walk frames.

        2. In Unity Project view, select Anjinho_spritesheet.png or keep it under Assets/.
           Run: Tools > Slice Anjinho Spritesheet

        3. Run: Tools > Build Anjinho Animations
           Output: Assets/Animations/Anjinho/*.anim

        4. Run: Tools > Build Anjinho Animator Controller
           Output: Assets/Animations/Anjinho/AnjinhoController.controller

        5. Add PlayerController to the player GameObject.
           Required components: Rigidbody2D, Animator, SpriteRenderer.

        6. Assign Assets/Animations/Anjinho/AnjinhoController.controller to the Animator.
           PlayerController updates moveX, moveY and isMoving automatically.
        */
    }
}
